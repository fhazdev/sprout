# Created here because it cannot be used until its DNS record is added by hand.
resource "aws_acm_certificate" "web" {
  provider = aws.us_east_1

  domain_name       = var.environment == "prod" ? "sprout.franciscoherrera.me" : "sprout-${var.environment}.franciscoherrera.me"
  validation_method = "DNS"

  lifecycle {
    create_before_destroy = true
  }
}
