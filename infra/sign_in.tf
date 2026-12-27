locals {
  sign_in_domain = "${local.name}-franciscoherrera"
  sign_in_host   = "${local.sign_in_domain}.auth.us-west-2.amazoncognito.com"

  # Dev is also used by the web app when it runs on your own computer.
  web_addresses = concat(["https://${local.domain}"], local.is_prod ? [] : ["http://localhost:5173"])

  # The Android app's ID, which opens the app when the browser finishes signing in.
  android_scheme = local.is_prod ? "me.franciscoherrera.sprout" : "me.franciscoherrera.sprout.${var.environment}"

  clients = {
    web = {
      callback_urls        = [for address in local.web_addresses : "${address}/auth/callback"]
      logout_urls          = [for address in local.web_addresses : "${address}/"]
      refresh_token_expiry = 30
    }
    android = {
      callback_urls        = ["${local.android_scheme}://auth/callback"]
      logout_urls          = ["${local.android_scheme}://auth/signed-out"]
      refresh_token_expiry = 90
    }
  }
}

resource "aws_cognito_user_pool" "main" {
  name                = local.name
  user_pool_tier      = "ESSENTIALS" # Free for the first 10,000 people a month
  deletion_protection = local.is_prod ? "ACTIVE" : "INACTIVE"

  # People can only come from Google. This does not block them.
  admin_create_user_config {
    allow_admin_create_user_only = true
  }
}

resource "aws_cognito_user_pool_domain" "main" {
  user_pool_id = aws_cognito_user_pool.main.id
  domain       = local.sign_in_domain
}

resource "aws_cognito_identity_provider" "google" {
  user_pool_id  = aws_cognito_user_pool.main.id
  provider_name = "Google"
  provider_type = "Google"

  # AWS returns the secret when Terraform reads this, so it is also in the state, which only this account can read.
  provider_details = {
    client_id        = data.aws_ssm_parameter.settings["google-client-id"].value
    client_secret    = data.aws_ssm_parameter.settings["google-client-secret"].value
    authorize_scopes = "openid email profile"
  }

  # The API refuses everyone if email_verified is missing.
  attribute_mapping = {
    username       = "sub"
    email          = "email"
    email_verified = "email_verified"
    name           = "name"
  }

  lifecycle {
    # Cognito fills in Google's addresses by itself.
    ignore_changes = [
      provider_details["attributes_url"],
      provider_details["attributes_url_add_attributes"],
      provider_details["authorize_url"],
      provider_details["oidc_issuer"],
      provider_details["token_request_method"],
      provider_details["token_url"],
    ]
  }
}

resource "aws_cognito_user_pool_client" "app" {
  for_each = local.clients

  user_pool_id = aws_cognito_user_pool.main.id
  name         = each.key

  # Both apps run on people's own devices, where a secret could be read, so they use PKCE instead.
  generate_secret                      = false
  allowed_oauth_flows_user_pool_client = true
  allowed_oauth_flows                  = ["code"]
  supported_identity_providers         = [aws_cognito_identity_provider.google.provider_name]
  callback_urls                        = each.value.callback_urls
  logout_urls                          = each.value.logout_urls

  # aws.cognito.signin.user.admin is left out because it would let people change their own email.
  allowed_oauth_scopes = ["openid", "email", "profile"]

  explicit_auth_flows           = ["ALLOW_REFRESH_TOKEN_AUTH"]
  enable_token_revocation       = true
  prevent_user_existence_errors = "ENABLED"

  access_token_validity  = 60
  id_token_validity      = 60
  refresh_token_validity = each.value.refresh_token_expiry

  token_validity_units {
    access_token  = "minutes"
    id_token      = "minutes"
    refresh_token = "days"
  }
}
