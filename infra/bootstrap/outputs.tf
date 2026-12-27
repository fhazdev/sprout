output "certificate_dns_record" {
  description = "Add this record in Cloudflare, set to DNS only."
  value = {
    for option in aws_acm_certificate.web.domain_validation_options : option.domain_name => {
      type   = option.resource_record_type
      name   = option.resource_record_name
      target = option.resource_record_value
    }
  }
}

output "github_role_arns" {
  description = "The roles that GitHub Actions signs in to."
  value       = { for name, role in aws_iam_role.github : name => role.arn }
}
