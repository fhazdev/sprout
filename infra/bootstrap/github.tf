# Lets GitHub Actions sign in to AWS without a stored key.

locals {
  # GitHub adds the owner's and the repo's IDs, so that nobody can reuse the names later. To look it up:
  # gh api repos/fhazdev/sprout/actions/oidc/customization/sub
  github_repo = "repo:fhazdev@4829198/sprout@1509458099"

  github_roles = {
    # Used by pull requests. GitHub never gives a token to pull requests from forks.
    plan = {
      subject = "${local.github_repo}:pull_request"
      policy  = "arn:aws:iam::aws:policy/ReadOnlyAccess"
    }
    # Used by deployments. The GitHub environment must only allow the main branch.
    deploy = {
      subject = "${local.github_repo}:environment:${var.environment}"
      policy  = "arn:aws:iam::aws:policy/PowerUserAccess"
    }
  }
}

resource "aws_iam_openid_connect_provider" "github" {
  url            = "https://token.actions.githubusercontent.com"
  client_id_list = ["sts.amazonaws.com"]
}

data "aws_iam_policy_document" "github_trust" {
  for_each = local.github_roles

  statement {
    actions = ["sts:AssumeRoleWithWebIdentity"]

    principals {
      type        = "Federated"
      identifiers = [aws_iam_openid_connect_provider.github.arn]
    }

    condition {
      test     = "StringEquals"
      variable = "token.actions.githubusercontent.com:aud"
      values   = ["sts.amazonaws.com"]
    }

    condition {
      test     = "StringEquals"
      variable = "token.actions.githubusercontent.com:sub"
      values   = [each.value.subject]
    }
  }
}

resource "aws_iam_role" "github" {
  for_each = local.github_roles

  name               = "${local.name}-github-${each.key}"
  assume_role_policy = data.aws_iam_policy_document.github_trust[each.key].json
}

resource "aws_iam_role_policy_attachment" "github" {
  for_each = local.github_roles

  role       = aws_iam_role.github[each.key].name
  policy_arn = each.value.policy
}

# A plan reads the settings under /terraform, but never needs the database passwords.
data "aws_iam_policy_document" "github_plan" {
  statement {
    effect  = "Deny"
    actions = ["ssm:GetParameter", "ssm:GetParameters", "ssm:GetParametersByPath", "ssm:GetParameterHistory"]
    resources = [
      for folder in ["api", "migrations"] :
      "arn:aws:ssm:us-west-2:${data.aws_caller_identity.current.account_id}:parameter/sprout/${var.environment}/${folder}*"
    ]
  }

  # Reading by path is checked against the path that was asked for, so this covers its parents too.
  statement {
    effect    = "Deny"
    actions   = ["ssm:GetParametersByPath"]
    resources = ["*"]
  }
}

resource "aws_iam_role_policy" "github_plan" {
  name   = "no-database-passwords"
  role   = aws_iam_role.github["plan"].name
  policy = data.aws_iam_policy_document.github_plan.json
}

# PowerUserAccess cannot manage roles, and the API needs one. This allows Sprout's own roles, but not the two above.
data "aws_iam_policy_document" "github_deploy" {
  statement {
    actions = [
      "iam:AttachRolePolicy",
      "iam:CreateRole",
      "iam:DeleteRole",
      "iam:DeleteRolePolicy",
      "iam:DetachRolePolicy",
      "iam:GetRole",
      "iam:GetRolePolicy",
      "iam:ListAttachedRolePolicies",
      "iam:ListInstanceProfilesForRole",
      "iam:ListRolePolicies",
      "iam:ListRoleTags",
      "iam:PassRole",
      "iam:PutRolePolicy",
      "iam:TagRole",
      "iam:UntagRole",
      "iam:UpdateAssumeRolePolicy",
      "iam:UpdateRole",
    ]
    resources = ["arn:aws:iam::${data.aws_caller_identity.current.account_id}:role/${local.name}-*"]
  }

  statement {
    effect      = "Deny"
    not_actions = ["iam:Get*", "iam:List*"]
    resources   = ["arn:aws:iam::${data.aws_caller_identity.current.account_id}:role/${local.name}-github-*"]
  }
}

resource "aws_iam_role_policy" "github_deploy" {
  name   = "manage-sprout-roles"
  role   = aws_iam_role.github["deploy"].name
  policy = data.aws_iam_policy_document.github_deploy.json
}
