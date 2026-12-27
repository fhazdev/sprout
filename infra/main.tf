data "aws_caller_identity" "current" {}

locals {
  name    = "sprout-${var.environment}"
  is_prod = var.environment == "prod"
  domain  = local.is_prod ? "sprout.franciscoherrera.me" : "sprout-${var.environment}.franciscoherrera.me"

  log_retention_days = local.is_prod ? 30 : 7

  parameter_path = "/sprout/${var.environment}"
}

# Stops the run if the environment does not match the AWS account, because each account has only its own bucket.
data "aws_s3_bucket" "state" {
  bucket = "${local.name}-terraform-state-${data.aws_caller_identity.current.account_id}"
}

# Settings that are not in this public repo. They are saved by hand: see docs/setup/aws.md.
data "aws_ssm_parameter" "settings" {
  for_each = toset(["alert-email", "google-client-id", "google-client-secret"])

  name = "${local.parameter_path}/terraform/${each.key}"
}
