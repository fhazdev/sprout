# Runs against a pretend AWS, so it needs no account and creates nothing.

mock_provider "aws" {
  mock_data "aws_caller_identity" {
    defaults = { account_id = "123456789012" }
  }
  mock_data "aws_iam_policy_document" {
    defaults = { json = "{}" }
  }
  mock_data "aws_ssm_parameter" {
    defaults = { value = "test@example.com" }
  }
  mock_resource "aws_iam_role" {
    defaults = { arn = "arn:aws:iam::123456789012:role/test" }
  }
  mock_resource "aws_lambda_function" {
    defaults = {
      arn        = "arn:aws:lambda:us-west-2:123456789012:function:test"
      invoke_arn = "arn:aws:apigateway:us-west-2:lambda:path/2015-03-31/functions/test/invocations"
    }
  }
  mock_resource "aws_cloudwatch_log_group" {
    defaults = { arn = "arn:aws:logs:us-west-2:123456789012:log-group:test" }
  }
  mock_resource "aws_cloudfront_function" {
    defaults = { arn = "arn:aws:cloudfront::123456789012:function/test" }
  }
  mock_resource "aws_apigatewayv2_api" {
    defaults = {
      api_endpoint  = "https://test.execute-api.us-west-2.amazonaws.com"
      execution_arn = "arn:aws:execute-api:us-west-2:123456789012:test"
    }
  }
  mock_resource "aws_sns_topic" {
    defaults = { arn = "arn:aws:sns:us-west-2:123456789012:test" }
  }
}

mock_provider "aws" {
  alias = "us_east_1"
  mock_data "aws_acm_certificate" {
    defaults = { arn = "arn:aws:acm:us-east-1:123456789012:certificate/test" }
  }
}

run "dev" {
  variables {
    environment = "dev"
  }

  assert {
    condition     = output.address == "https://sprout-dev.franciscoherrera.me"
    error_message = "Dev has its own address."
  }

  assert {
    condition     = [for route in aws_apigatewayv2_route.main : route.route_key if route.authorization_type != "JWT"] == ["GET /api/v1/health", "POST /api/v1/browser-errors", "POST /api/v1/page-loads", "POST /api/v1/visits"]
    error_message = "Only the health check and what the web app records may be open to people who have not signed in."
  }

  assert {
    condition     = toset([for route in aws_apigatewayv2_stage.main.route_settings : "${route.route_key} ${route.throttling_rate_limit}"]) == toset(["POST /api/v1/browser-errors 1", "POST /api/v1/page-loads 1", "POST /api/v1/visits 1"])
    error_message = "Anyone can call these, so each needs a tight limit."
  }

  assert {
    condition     = aws_lambda_function.api.environment[0].variables["TelemetryJob__TimeZone"] == aws_lambda_function.telemetry_job.environment[0].variables["TelemetryJob__TimeZone"]
    error_message = "The report must use the same days as the job that added them up."
  }

  assert {
    condition     = aws_lambda_function.api.environment[0].variables["SignIn__UserPoolId"] == aws_cognito_user_pool.main.id
    error_message = "Deleting an account must delete the person from Cognito too."
  }

  assert {
    condition     = aws_iam_role.api.permissions_boundary == "arn:aws:iam::aws:policy/PowerUserAccess"
    error_message = "Without this limit, deployments cannot manage the API's role."
  }

  assert {
    condition = alltrue([
      for client in aws_cognito_user_pool_client.app : client.allowed_oauth_scopes == toset(["openid", "email", "profile"])
    ])
    error_message = "Any other scope could let people change their own email."
  }

  assert {
    condition     = contains(aws_cognito_user_pool_client.app["web"].callback_urls, "http://localhost:5173/auth/callback")
    error_message = "The web app must be able to sign in to dev from your own computer."
  }

  assert {
    condition     = aws_cloudwatch_log_group.api.retention_in_days == 7 && aws_cloudwatch_log_group.gateway.retention_in_days == 7
    error_message = "Dev keeps logs for 7 days."
  }

  assert {
    condition     = length(aws_cloudwatch_metric_alarm.server_errors) == 0 && length(aws_cloudwatch_metric_alarm.telemetry_job) == 0
    error_message = "Dev does not send alarms."
  }

  assert {
    condition     = length(aws_scheduler_schedule.telemetry_job) == 0
    error_message = "On dev, the telemetry job must only run when asked, because it wakes the database."
  }

  assert {
    condition     = aws_lambda_function.telemetry_job.environment[0].variables["TelemetryJob__LogRetentionDays"] == "7"
    error_message = "The telemetry job must know how long logs are kept, to fill in missing days."
  }

  assert {
    condition     = aws_iam_role.telemetry_job.permissions_boundary == "arn:aws:iam::aws:policy/PowerUserAccess"
    error_message = "Without this limit, deployments cannot manage the telemetry job's role."
  }

  assert {
    condition     = aws_lambda_function.api.environment[0].variables["Access__SampleLists"] == "true"
    error_message = "New accounts on dev start with sample lists."
  }
}

run "prod" {
  variables {
    environment = "prod"
  }

  assert {
    condition     = output.address == "https://sprout.franciscoherrera.me"
    error_message = "Prod has the main address."
  }

  assert {
    condition     = aws_cognito_user_pool_client.app["web"].callback_urls == toset(["https://sprout.franciscoherrera.me/auth/callback"])
    error_message = "Prod must only send people back to its own address."
  }

  assert {
    condition     = aws_cognito_user_pool.main.deletion_protection == "ACTIVE"
    error_message = "Prod accounts must be protected from deletion."
  }

  assert {
    condition     = aws_cloudwatch_log_group.api.retention_in_days == 30 && aws_cloudwatch_log_group.gateway.retention_in_days == 30
    error_message = "Prod keeps logs for 30 days."
  }

  assert {
    condition     = length(aws_cloudwatch_metric_alarm.server_errors) == 1 && length(aws_cloudwatch_metric_alarm.telemetry_job) == 1
    error_message = "Prod sends an alarm for server errors, and if the telemetry job fails."
  }

  assert {
    condition     = length(aws_scheduler_schedule.telemetry_job) == 1
    error_message = "Prod runs the telemetry job every day."
  }

  assert {
    condition     = aws_scheduler_schedule.telemetry_job[0].schedule_expression_timezone == aws_lambda_function.telemetry_job.environment[0].variables["TelemetryJob__TimeZone"]
    error_message = "The telemetry job must run soon after its own day ends."
  }

  assert {
    condition     = aws_iam_role.telemetry_schedule[0].permissions_boundary == "arn:aws:iam::aws:policy/PowerUserAccess"
    error_message = "Without this limit, deployments cannot manage the schedule's role."
  }

  assert {
    condition     = !contains(keys(aws_lambda_function.api.environment[0].variables), "Access__SampleLists")
    error_message = "Prod must never add sample lists to someone's account."
  }
}

run "unknown_environment" {
  command = plan

  variables {
    environment = "staging"
  }

  expect_failures = [var.environment]
}
