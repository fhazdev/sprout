#!/usr/bin/env bash
# Checks a deployment from outside: the new web app is served, the API is running, and it refuses strangers.
# Usage: check-deployment.sh <address> <the index.html that was deployed>
# ATTEMPTS and WAIT_SECONDS can be set to make it give up sooner when testing it.
# shellcheck disable=SC2329 # The checks are called by name
set -uo pipefail

address=$1
index=$2
attempts=${ATTEMPTS:-12}

# CloudFront can serve an older answer for a few seconds, so each check gets about a minute.
check() {
  local name=$1 attempt
  shift
  for ((attempt = 1; attempt <= attempts; attempt++)); do
    if "$@"; then
      echo "ok: $name"
      return 0
    fi
    sleep "${WAIT_SECONDS:-5}"
  done
  echo "::error::Failed: $name"
  return 1
}

get() {
  curl --silent --show-error --max-time 30 "$@"
}

new_web_app() {
  get --fail "$address/" | cmp --silent - "$index"
}

has_settings() {
  get --fail "$address/config.json" | grep --quiet userPoolId
}

api_runs() {
  get --fail "$address/api/v1/health" | grep --quiet '"status":"ok"'
}

refuses_strangers() {
  [[ $(get --output /dev/null --write-out '%{http_code}' "$address/api/v1/lists") == 401 ]]
}

failed=0
check "the new web app is served" new_web_app || failed=1
check "the web app has its settings" has_settings || failed=1
check "the API is running" api_runs || failed=1
check "the API refuses people who have not signed in" refuses_strangers || failed=1
exit "$failed"
