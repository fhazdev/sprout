terraform {
  required_version = "~> 1.15"

  required_providers {
    aws = {
      source  = "hashicorp/aws"
      version = "~> 6.75"
    }
  }

  # The bucket name contains the account ID, so it is given to terraform init. See docs/setup/aws.md.
  backend "s3" {
    key          = "bootstrap.tfstate"
    region       = "us-west-2"
    use_lockfile = true
  }
}
