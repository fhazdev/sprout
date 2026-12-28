#!/usr/bin/env bash
# Checks that the API can sign in to its database and read it, with its own settings and login.
# It calls the function directly, because API Gateway refuses this request to anyone who has not signed in.
# Usage: check-database.sh <function name>
set -euo pipefail

path=/api/v1/health/database
request=$(jq --null-input --arg path "$path" '{
  version: "2.0", routeKey: "$default", rawPath: $path, rawQueryString: "", isBase64Encoded: false,
  headers: { host: "deployment" },
  requestContext: { domainName: "deployment", requestId: "deployment", stage: "$default",
    http: { method: "GET", path: $path } }
}')

response=$(mktemp)
aws lambda invoke --function-name "$1" --cli-binary-format raw-in-base64-out --payload "$request" "$response" > /dev/null

if ! jq --exit-status '.statusCode == 200' "$response" > /dev/null; then
  echo "::error::The API cannot use its database. Check the api/ConnectionStrings/Sprout setting, then the API's logs."
  exit 1
fi
echo "ok: the API can use its database"
