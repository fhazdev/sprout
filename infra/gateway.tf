locals {
  token_issuer = "https://cognito-idp.us-west-2.amazonaws.com/${aws_cognito_user_pool.main.id}"
  client_ids   = [for client in aws_cognito_user_pool_client.app : client.id]

  # Anyone can send these. One that is refused is not counted, and the sender does not notice.
  recording_routes = ["POST /api/v1/browser-errors", "POST /api/v1/page-loads", "POST /api/v1/visits"]

  routes = merge(
    {
      "ANY /api/{proxy+}"  = { signed_in = true }
      "GET /api/v1/health" = { signed_in = false }
    },
    { for route in local.recording_routes : route => { signed_in = false } }
  )
}

resource "aws_apigatewayv2_api" "main" {
  name          = local.name
  protocol_type = "HTTP"
}

# The API checks tokens as well. This refuses the rest before they start, and pay for, the API.
resource "aws_apigatewayv2_authorizer" "cognito" {
  api_id           = aws_apigatewayv2_api.main.id
  name             = "cognito"
  authorizer_type  = "JWT"
  identity_sources = ["$request.header.Authorization"]

  jwt_configuration {
    issuer   = local.token_issuer
    audience = local.client_ids
  }
}

resource "aws_apigatewayv2_integration" "api" {
  api_id                 = aws_apigatewayv2_api.main.id
  integration_type       = "AWS_PROXY"
  integration_uri        = aws_lambda_function.api.invoke_arn
  payload_format_version = "2.0"

  # The API logs this, which links its log lines to the gateway's.
  request_parameters = { "overwrite:header.X-Gateway-Request-Id" = "$context.requestId" }
}

resource "aws_apigatewayv2_route" "main" {
  for_each = local.routes

  api_id             = aws_apigatewayv2_api.main.id
  route_key          = each.key
  target             = "integrations/${aws_apigatewayv2_integration.api.id}"
  authorization_type = each.value.signed_in ? "JWT" : "NONE"
  authorizer_id      = each.value.signed_in ? aws_apigatewayv2_authorizer.cognito.id : null
}

resource "aws_lambda_permission" "gateway" {
  statement_id  = "api-gateway"
  action        = "lambda:InvokeFunction"
  function_name = aws_lambda_function.api.function_name
  principal     = "apigateway.amazonaws.com"
  source_arn    = "${aws_apigatewayv2_api.main.execution_arn}/*/*"
}

resource "aws_cloudwatch_log_group" "gateway" {
  name              = "/aws/vendedlogs/${local.name}-gateway"
  retention_in_days = local.log_retention_days
}

resource "aws_apigatewayv2_stage" "main" {
  api_id      = aws_apigatewayv2_api.main.id
  name        = "$default"
  auto_deploy = true

  # For everyone together. Protects the free tier if someone floods the API.
  default_route_settings {
    throttling_rate_limit  = 20
    throttling_burst_limit = 40
  }

  dynamic "route_settings" {
    for_each = local.recording_routes

    content {
      route_key              = route_settings.value
      throttling_rate_limit  = 1
      throttling_burst_limit = 5
    }
  }

  # No IP addresses, and no paths, because anyone can put anything in those.
  access_log_settings {
    destination_arn = aws_cloudwatch_log_group.gateway.arn
    format = jsonencode({
      requestId    = "$context.requestId"
      method       = "$context.httpMethod"
      route        = "$context.routeKey"
      status       = "$context.status"
      ms           = "$context.responseLatency"
      refusal      = "$context.error.responseType"
      gatewayError = "$context.integrationErrorMessage"
    })
  }

  # AWS refuses settings for a route that does not exist yet.
  depends_on = [aws_apigatewayv2_route.main]
}
