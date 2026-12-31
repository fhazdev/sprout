output "address" {
  description = "Where the web app is served."
  value       = "https://${local.domain}"
}

output "dns_record" {
  description = "Add this record in Cloudflare, set to DNS only."
  value = {
    type   = "CNAME"
    name   = local.domain
    target = aws_cloudfront_distribution.main.domain_name
  }
}

# Used by deployments.
output "api_function_name" {
  value = aws_lambda_function.api.function_name
}

output "telemetry_job_function_name" {
  value = aws_lambda_function.telemetry_job.function_name
}

output "web_bucket" {
  value = aws_s3_bucket.web.id
}

# Used by the Android app.
output "sign_in" {
  value = {
    user_pool_id      = aws_cognito_user_pool.main.id
    android_client_id = aws_cognito_user_pool_client.app["android"].id
    host              = local.sign_in_host
  }
}
