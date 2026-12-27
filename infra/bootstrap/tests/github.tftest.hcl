# Runs against a pretend AWS, so it needs no account and creates nothing.

mock_provider "aws" {
  mock_data "aws_caller_identity" {
    defaults = { account_id = "123456789012" }
  }
  mock_data "aws_iam_policy_document" {
    defaults = { json = "{}" }
  }
}

mock_provider "aws" {
  alias = "us_east_1"
}

# A pretend AWS has no bucket to import.
override_resource {
  target = aws_s3_bucket.state
}

run "dev" {
  command = plan

  variables {
    environment = "dev"
  }

  assert {
    condition     = toset(keys(aws_iam_role.github)) == toset(["deploy", "plan"])
    error_message = "Dev has a role for deployments and one for pull requests."
  }

  assert {
    condition = alltrue([
      for statement in data.aws_iam_policy_document.github_deploy.statement :
      length(setintersection(statement.actions, ["iam:AttachRolePolicy", "iam:CreateRole", "iam:PutRolePolicy"])) == 0 ||
      contains([for condition in statement.condition : condition.variable], "iam:PermissionsBoundary")
      if statement.actions != null
    ])
    error_message = "Deployments must not be able to give a role more access than they have."
  }
}

run "prod" {
  command = plan

  variables {
    environment = "prod"
  }

  assert {
    condition     = keys(aws_iam_role.github) == ["deploy"]
    error_message = "Pull requests must not have access to prod."
  }
}
