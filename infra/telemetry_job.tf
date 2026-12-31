# Adds up the API's logs once a day. See docs/plan.md, under "Telemetry". In dev it only runs when asked:
# docs/setup/aws.md says how.

locals {
  # Where the job's days, and those in the report, begin and end. Changing it once prod has totals makes saved days overlap with new ones.
  telemetry_time_zone = "America/Phoenix"
}

resource "aws_cloudwatch_log_group" "telemetry_job" {
  name              = "/aws/lambda/${local.name}-telemetry-job"
  retention_in_days = local.log_retention_days
}

data "aws_iam_policy_document" "telemetry_job" {
  statement {
    sid       = "WriteLogs"
    actions   = ["logs:CreateLogStream", "logs:PutLogEvents"]
    resources = ["${aws_cloudwatch_log_group.telemetry_job.arn}:*"]
  }

  statement {
    sid       = "ReadLogs"
    actions   = ["logs:FilterLogEvents"]
    resources = ["${aws_cloudwatch_log_group.api.arn}:*", "${aws_cloudwatch_log_group.gateway.arn}:*"]
  }

  # The API's settings have the database's connection string. Only this job can read Neon's API key.
  statement {
    sid     = "ReadSettings"
    actions = ["ssm:GetParametersByPath"]
    resources = [
      for folder in ["api", "telemetry"] :
      "arn:aws:ssm:us-west-2:${data.aws_caller_identity.current.account_id}:parameter${local.parameter_path}/${folder}"
    ]
  }

  statement {
    sid       = "ReadSpend"
    actions   = ["budgets:ViewBudget"]
    resources = [aws_budgets_budget.main["total"].arn]
  }
}

resource "aws_iam_role" "telemetry_job" {
  name                 = "${local.name}-telemetry-job"
  assume_role_policy   = data.aws_iam_policy_document.api_trust.json
  permissions_boundary = aws_iam_role.api.permissions_boundary
}

resource "aws_iam_role_policy" "telemetry_job" {
  name   = "telemetry-job"
  role   = aws_iam_role.telemetry_job.name
  policy = data.aws_iam_policy_document.telemetry_job.json
}

resource "aws_lambda_function" "telemetry_job" {
  function_name = "${local.name}-telemetry-job"
  role          = aws_iam_role.telemetry_job.arn
  runtime       = "dotnet10"
  architectures = ["arm64"]
  handler       = "Sprout.TelemetryJob"
  filename      = data.archive_file.placeholder.output_path
  memory_size   = 1024
  timeout       = 300

  environment {
    variables = {
      ParameterStore__Path           = "${local.parameter_path}/api"
      ParameterStore__OptionalPath   = "${local.parameter_path}/telemetry"
      TelemetryJob__ApiLogGroup      = aws_cloudwatch_log_group.api.name
      TelemetryJob__GatewayLogGroup  = aws_cloudwatch_log_group.gateway.name
      TelemetryJob__LogRetentionDays = local.log_retention_days
      TelemetryJob__TimeZone         = local.telemetry_time_zone
      TelemetryJob__AccountId        = data.aws_caller_identity.current.account_id
      TelemetryJob__Budget           = aws_budgets_budget.main["total"].name
    }
  }

  logging_config {
    log_format = "Text"
    log_group  = aws_cloudwatch_log_group.telemetry_job.name
  }

  lifecycle {
    ignore_changes = [filename]
  }

  depends_on = [aws_iam_role_policy.telemetry_job]
}

# Each run also does what the one before it missed, so trying again at once would only send a second alarm.
resource "aws_lambda_function_event_invoke_config" "telemetry_job" {
  function_name          = aws_lambda_function.telemetry_job.function_name
  maximum_retry_attempts = 0
}

data "aws_iam_policy_document" "telemetry_schedule_trust" {
  statement {
    actions = ["sts:AssumeRole"]

    principals {
      type        = "Service"
      identifiers = ["scheduler.amazonaws.com"]
    }

    # Stops a schedule in someone else's account from using this role.
    condition {
      test     = "StringEquals"
      variable = "aws:SourceAccount"
      values   = [data.aws_caller_identity.current.account_id]
    }
  }
}

data "aws_iam_policy_document" "telemetry_schedule" {
  statement {
    actions   = ["lambda:InvokeFunction"]
    resources = [aws_lambda_function.telemetry_job.arn]
  }
}

resource "aws_iam_role" "telemetry_schedule" {
  count = local.is_prod ? 1 : 0

  name                 = "${local.name}-telemetry-schedule"
  assume_role_policy   = data.aws_iam_policy_document.telemetry_schedule_trust.json
  permissions_boundary = aws_iam_role.api.permissions_boundary
}

resource "aws_iam_role_policy" "telemetry_schedule" {
  count = local.is_prod ? 1 : 0

  name   = "run-the-job"
  role   = aws_iam_role.telemetry_schedule[0].name
  policy = data.aws_iam_policy_document.telemetry_schedule.json
}

# Two hours after a day ends, so that its last log lines have arrived.
resource "aws_scheduler_schedule" "telemetry_job" {
  count = local.is_prod ? 1 : 0

  name                         = "${local.name}-telemetry-job"
  schedule_expression          = "cron(0 2 * * ? *)"
  schedule_expression_timezone = local.telemetry_time_zone

  flexible_time_window {
    mode = "OFF"
  }

  target {
    arn      = aws_lambda_function.telemetry_job.arn
    role_arn = aws_iam_role.telemetry_schedule[0].arn
  }

  depends_on = [aws_iam_role_policy.telemetry_schedule]
}

resource "aws_cloudwatch_metric_alarm" "telemetry_job" {
  count = local.is_prod ? 1 : 0

  alarm_name          = "${local.name}-telemetry-job"
  alarm_description   = "Sprout's daily telemetry job failed."
  namespace           = "AWS/Lambda"
  metric_name         = "Errors"
  dimensions          = { FunctionName = aws_lambda_function.telemetry_job.function_name }
  statistic           = "Sum"
  period              = 300
  evaluation_periods  = 1
  comparison_operator = "GreaterThanOrEqualToThreshold"
  threshold           = 1
  treat_missing_data  = "notBreaching"
  alarm_actions       = [aws_sns_topic.alerts[0].arn]
}
