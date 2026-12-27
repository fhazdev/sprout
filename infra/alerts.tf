locals {
  alert_email = data.aws_ssm_parameter.settings["alert-email"].value

  # US dollars a month.
  budgets = {
    total      = { limit = 5, services = [] }
    cloudwatch = { limit = local.is_prod ? 2 : 1, services = ["AmazonCloudWatch"] }
  }
}

resource "aws_budgets_budget" "main" {
  for_each = local.budgets

  name         = "${local.name}-${each.key}"
  budget_type  = "COST"
  time_unit    = "MONTHLY"
  limit_amount = each.value.limit
  limit_unit   = "USD"

  dynamic "cost_filter" {
    for_each = length(each.value.services) > 0 ? [each.value.services] : []

    content {
      name   = "Service"
      values = cost_filter.value
    }
  }

  notification {
    notification_type          = "ACTUAL"
    comparison_operator        = "GREATER_THAN"
    threshold                  = 100
    threshold_type             = "PERCENTAGE"
    subscriber_email_addresses = [local.alert_email]
  }
}

resource "aws_sns_topic" "alerts" {
  count = local.is_prod ? 1 : 0

  name = "${local.name}-alerts"
}

resource "aws_sns_topic_subscription" "alerts" {
  count = local.is_prod ? 1 : 0

  topic_arn = aws_sns_topic.alerts[0].arn
  protocol  = "email"
  endpoint  = local.alert_email
}

resource "aws_cloudwatch_metric_alarm" "server_errors" {
  count = local.is_prod ? 1 : 0

  alarm_name          = "${local.name}-server-errors"
  alarm_description   = "Sprout had 5 or more server errors in 5 minutes."
  namespace           = "AWS/ApiGateway"
  metric_name         = "5xx"
  dimensions          = { ApiId = aws_apigatewayv2_api.main.id }
  statistic           = "Sum"
  period              = 300
  evaluation_periods  = 1
  comparison_operator = "GreaterThanOrEqualToThreshold"
  threshold           = 5
  treat_missing_data  = "notBreaching"
  alarm_actions       = [aws_sns_topic.alerts[0].arn]
}
