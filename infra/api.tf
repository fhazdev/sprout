resource "aws_cloudwatch_log_group" "api" {
  name              = "/aws/lambda/${local.name}-api"
  retention_in_days = local.log_retention_days
}

data "aws_iam_policy_document" "api_trust" {
  statement {
    actions = ["sts:AssumeRole"]

    principals {
      type        = "Service"
      identifiers = ["lambda.amazonaws.com"]
    }
  }
}

data "aws_iam_policy_document" "api" {
  statement {
    sid       = "WriteLogs"
    actions   = ["logs:CreateLogStream", "logs:PutLogEvents"]
    resources = ["${aws_cloudwatch_log_group.api.arn}:*"]
  }

  # The key that encrypts these already lets everyone in the account use it through Parameter Store.
  statement {
    sid       = "ReadSettings"
    actions   = ["ssm:GetParametersByPath"]
    resources = ["arn:aws:ssm:us-west-2:${data.aws_caller_identity.current.account_id}:parameter${local.parameter_path}/api"]
  }

  statement {
    sid       = "DeleteAccounts"
    actions   = ["cognito-idp:AdminDeleteUser"]
    resources = [aws_cognito_user_pool.main.arn]
  }
}

resource "aws_iam_role" "api" {
  name               = "${local.name}-api"
  assume_role_policy = data.aws_iam_policy_document.api_trust.json

  # Deployments can only manage roles that have this limit. See bootstrap/github.tf.
  permissions_boundary = "arn:aws:iam::aws:policy/PowerUserAccess"
}

resource "aws_iam_role_policy" "api" {
  name   = "api"
  role   = aws_iam_role.api.name
  policy = data.aws_iam_policy_document.api.json
}

# Terraform creates the function, and each deployment replaces its code.
data "archive_file" "placeholder" {
  type        = "zip"
  output_path = "${path.module}/.terraform/placeholder.zip"

  source {
    filename = "README.txt"
    content  = "Replaced by the first deployment."
  }
}

resource "aws_lambda_function" "api" {
  function_name = "${local.name}-api"
  role          = aws_iam_role.api.arn
  runtime       = "dotnet10"
  architectures = ["arm64"]
  handler       = "Sprout.Api"
  filename      = data.archive_file.placeholder.output_path
  memory_size   = 1024
  timeout       = 29 # API Gateway gives up after 30

  environment {
    variables = merge(
      {
        # Leaves the API's own JSON lines as they are, instead of adding the time and request ID in front.
        AWS_LAMBDA_HANDLER_LOG_FORMAT = "Unformatted"

        ParameterStore__Path                       = "${local.parameter_path}/api"
        Authentication__Schemes__Bearer__Authority = local.token_issuer
        SignIn__UserPoolId                         = aws_cognito_user_pool.main.id
        TelemetryJob__TimeZone                     = local.telemetry_time_zone
      },
      {
        for index, client_id in local.client_ids :
        "Authentication__Schemes__Bearer__ValidAudiences__${index}" => client_id
      },
      # New accounts start with some lists to try.
      local.is_prod ? {} : { Access__SampleLists = "true" }
    )
  }

  logging_config {
    log_format = "Text"
    log_group  = aws_cloudwatch_log_group.api.name
  }

  lifecycle {
    ignore_changes = [filename]
  }

  depends_on = [aws_iam_role_policy.api]
}
