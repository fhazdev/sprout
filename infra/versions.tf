terraform {
  required_version = "~> 1.15"

  required_providers {
    archive = {
      source  = "hashicorp/archive"
      version = "~> 2.8"
    }
    aws = {
      source  = "hashicorp/aws"
      version = "~> 6.75"
    }
  }

  # The bucket name contains the account ID, so it is given to terraform init. See docs/setup/aws.md.
  backend "s3" {
    key          = "main.tfstate"
    region       = "us-west-2"
    use_lockfile = true
  }
}
