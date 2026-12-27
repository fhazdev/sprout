locals {
  tags = {
    Project     = "Sprout"
    Environment = var.environment
    ManagedBy   = "Terraform"
  }
}

provider "aws" {
  region = "us-west-2"

  default_tags {
    tags = local.tags
  }
}

# CloudFront only accepts certificates from us-east-1.
provider "aws" {
  alias  = "us_east_1"
  region = "us-east-1"

  default_tags {
    tags = local.tags
  }
}
