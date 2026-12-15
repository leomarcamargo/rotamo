#!/usr/bin/env bash
# Smoke test of the generated Compose file: builds the images, starts everything, checks the realm, the services and the
# OpenBao seed, and removes what it started. It runs as its own Compose project ("rotamo-smoke") with the values of
# .env.example, so it never touches the .env file or the volumes of your "docker compose up".
#
# Needs Docker, the .NET SDK, curl and the host ports of the local platform free (stop "aspire run" and its containers).
set -euo pipefail

cd "$(dirname "$0")/../.."

env_file=deploy/compose/.env.example
compose=(docker compose --project-name rotamo-smoke --file deploy/compose/docker-compose.yaml --env-file "$env_file")

setting() {
  grep "^$1=" "$env_file" | cut -d= -f2- | tr -d '\r'
}

assert_equal() {
  if [[ "$2" != "$3" ]]; then
    echo "$1: expected '$2', got '$3'." >&2
    exit 1
  fi
  echo "ok  $1"
}

# The action of the sign-in form that Keycloak shows (a browser posts the credentials to it).
login_form_action() {
  local action
  action=$(tr '\n' ' ' | sed -n 's/.*<form[^>]*id="kc-form-login"[^>]*action="\([^"]*\)".*/\1/p' | sed 's/&amp;/\&/g')
  if [[ -z "$action" ]]; then
    echo 'The Keycloak sign-in form was not found.' >&2
    exit 1
  fi
  echo "$action"
}

cookie_jars=()

cleanup() {
  status=$?
  if ((${#cookie_jars[@]} > 0)); then
    rm -f "${cookie_jars[@]}"
  fi
  if ((status != 0)); then
    "${compose[@]}" ps --all || true
    "${compose[@]}" logs --tail 50 || true
  fi
  "${compose[@]}" down --volumes --remove-orphans
}

# A name that docker-compose.yaml uses and .env.example lacks would silently become an empty value.
warnings=$("${compose[@]}" config --quiet 2>&1)
if [[ "$warnings" == *"variable is not set"* ]]; then
  printf 'docker-compose.yaml and .env.example do not match:\n%s\n' "$warnings" >&2
  exit 1
fi

# Without LocalRegistry the SDK may pick another container runtime of the machine, which Compose cannot see.
for project in src/Platform/Rotamo.Setup src/Services/Accounts/Rotamo.Accounts.API src/Services/Files/Rotamo.Files.API src/Services/Fleet/Rotamo.Fleet.API src/Services/Fleet/Rotamo.Fleet.Worker src/Services/Rides/Rotamo.Rides.API src/Services/Rides/Rotamo.Rides.Worker src/Gateway/Rotamo.Gateway.API src/Web/Rotamo.Backoffice; do
  dotnet publish "$project" --configuration Release -t:PublishContainer -p:LocalRegistry=Docker
done

trap cleanup EXIT

"${compose[@]}" up --detach --build --wait --wait-timeout 300

token=$(curl --fail --silent --show-error \
  http://localhost:18080/realms/rotamo/protocol/openid-connect/token \
  --data grant_type=client_credentials \
  --data client_id=rotamo-rides \
  --data client_secret="$(setting KEYCLOAK_CLIENT_RIDES_SECRET)" \
  --data-urlencode 'scope=rotamo-fleet-api fleet.reservations.write fleet.telemetry.read' |
  sed -n 's/.*"access_token":"\([^"]*\)".*/\1/p')

payload=$(cut -d. -f2 <<<"$token" | tr '_-' '/+')
while ((${#payload} % 4)); do payload+='='; done
issuer=$(base64 --decode <<<"$payload" | sed -n 's/.*"iss":"\([^"]*\)".*/\1/p')
assert_equal 'Keycloak token issuer' http://localhost:18080/realms/rotamo "$issuer"

claims=$(base64 --decode <<<"$payload")
audience=$(sed -n 's/.*"aud":"\([^"]*\)".*/\1/p' <<<"$claims")
assert_equal 'Keycloak token audience' rotamo-fleet-api "$audience"
scopes=$(sed -n 's/.*"scope":"\([^"]*\)".*/\1/p' <<<"$claims" | tr ' ' '\n' | sort | paste -sd' ' -)
assert_equal 'Keycloak token scopes' 'fleet.reservations.write fleet.telemetry.read' "$scopes"

for service in accounts:5101 files:5106 fleet:5102 fleet-worker:5111 rides:5103 rides-worker:5112 gateway:5000 backoffice:5100; do
  status=$(curl --silent --output /dev/null --write-out '%{http_code}' "http://localhost:${service#*:}/health")
  assert_equal "${service%:*} /health" 200 "$status"
done

# An authenticated route: 401 without a token, and with the token of rides (audience and scope of Fleet) the request
# passes authentication and authorization and reaches the route, which answers 404 for a vehicle that does not exist.
telemetry=http://localhost:5102/api/v1/vehicles/00000000-0000-0000-0000-000000000001/telemetry/latest
status=$(curl --silent --output /dev/null --write-out '%{http_code}' "$telemetry")
assert_equal 'Fleet telemetry without a token' 401 "$status"
status=$(curl --silent --output /dev/null --write-out '%{http_code}' --header "Authorization: Bearer $token" "$telemetry")
assert_equal 'Fleet telemetry with the token of rides' 404 "$status"

# The same for Accounts: Rides reads the status of an account with the audience and the scope of Accounts, and gets 200
# (exists: false) for an account that never opened its profile.
accounts_token=$(curl --fail --silent --show-error \
  http://localhost:18080/realms/rotamo/protocol/openid-connect/token \
  --data grant_type=client_credentials \
  --data client_id=rotamo-rides \
  --data client_secret="$(setting KEYCLOAK_CLIENT_RIDES_SECRET)" \
  --data-urlencode 'scope=rotamo-accounts-api accounts.status.read' |
  sed -n 's/.*"access_token":"\([^"]*\)".*/\1/p')
account_status=http://localhost:5101/api/v1/accounts/00000000-0000-0000-0000-000000000001/status
status=$(curl --silent --output /dev/null --write-out '%{http_code}' "$account_status")
assert_equal 'Accounts status without a token' 401 "$status"
status=$(curl --silent --output /dev/null --write-out '%{http_code}' --header "Authorization: Bearer $accounts_token" "$account_status")
assert_equal 'Accounts status with the token of rides' 200 "$status"
status=$(curl --silent --output /dev/null --write-out '%{http_code}' --header "Authorization: Bearer $token" "$account_status")
assert_equal 'Accounts status with a token for Fleet' 401 "$status"

# Files is internal and only accepts the services that own a folder. Accounts asks for the audience and the scope of
# Files and reaches the route, which answers 404 for a file that does not exist. Rides gets a token for Fleet only.
files_token=$(curl --fail --silent --show-error \
  http://localhost:18080/realms/rotamo/protocol/openid-connect/token \
  --data grant_type=client_credentials \
  --data client_id=rotamo-accounts \
  --data client_secret="$(setting KEYCLOAK_CLIENT_ACCOUNTS_SECRET)" \
  --data-urlencode 'scope=rotamo-files-api files.read' |
  sed -n 's/.*"access_token":"\([^"]*\)".*/\1/p')
file=http://localhost:5106/api/v1/files/00000000-0000-0000-0000-000000000001
status=$(curl --silent --output /dev/null --write-out '%{http_code}' "$file")
assert_equal 'Files without a token' 401 "$status"
status=$(curl --silent --output /dev/null --write-out '%{http_code}' --header "Authorization: Bearer $files_token" "$file")
assert_equal 'Files with the token of accounts' 404 "$status"
status=$(curl --silent --output /dev/null --write-out '%{http_code}' --header "Authorization: Bearer $token" "$file")
assert_equal 'Files with a token for Fleet' 401 "$status"

# The gateway authenticates before it forwards: 401 without a token. The token of rides (audience of Fleet) is valid at the
# gateway and reaches Fleet, which refuses it for the operator route with 403. A route meant for services only has no route
# in the gateway: 404 even with a valid token. The API reference and its documents are served in Compose too.
vehicles=http://localhost:5000/api/v1/vehicles
status=$(curl --silent --output /dev/null --write-out '%{http_code}' "$vehicles")
assert_equal 'Gateway vehicles without a token' 401 "$status"
status=$(curl --silent --output /dev/null --write-out '%{http_code}' --header "Authorization: Bearer $token" "$vehicles")
assert_equal 'Gateway vehicles with the token of a service' 403 "$status"
status=$(curl --silent --output /dev/null --write-out '%{http_code}' --header "Authorization: Bearer $token" "http://localhost:5000${telemetry#http://localhost:5102}")
assert_equal 'Gateway telemetry has no route' 404 "$status"
status=$(curl --silent --output /dev/null --write-out '%{http_code}' http://localhost:5000/openapi/accounts.json)
assert_equal 'Gateway OpenAPI document of Accounts' 200 "$status"
status=$(curl --silent --output /dev/null --write-out '%{http_code}' http://localhost:5000/scalar/accounts)
assert_equal 'Gateway API reference' 200 "$status"

# Sign-in of the back office, the way a browser does it with a cookie jar: a protected page sends the browser to the form
# of Keycloak, the form is posted with the credentials of a seeded user, and Keycloak sends the browser back with a code
# that the back office exchanges for its session. An operator lands on the page it asked for, stays signed in, and an
# account (which has no operator role) is sent to the access denied page.
status=$(curl --silent --output /dev/null --write-out '%{http_code}' http://localhost:5100/vehicles)
assert_equal 'Back office page without a session' 302 "$status"

operator_jar=$(mktemp)
cookie_jars+=("$operator_jar")
form=$(curl --silent --show-error --location --cookie-jar "$operator_jar" --cookie "$operator_jar" http://localhost:5100/vehicles)
result=$(curl --silent --show-error --location --cookie-jar "$operator_jar" --cookie "$operator_jar" \
  --output /dev/null --write-out '%{http_code} %{url_effective}' \
  --data-urlencode username=operator@demo --data-urlencode 'password=Operator#Dev1' \
  "$(login_form_action <<<"$form")")
assert_equal 'Back office sign-in of an operator' '200 http://localhost:5100/vehicles' "$result"
status=$(curl --silent --output /dev/null --write-out '%{http_code}' --cookie "$operator_jar" http://localhost:5100/vehicles)
assert_equal 'Back office page with the session of an operator' 200 "$status"

account_jar=$(mktemp)
cookie_jars+=("$account_jar")
form=$(curl --silent --show-error --location --cookie-jar "$account_jar" --cookie "$account_jar" http://localhost:5100/vehicles)
result=$(curl --silent --show-error --location --cookie-jar "$account_jar" --cookie "$account_jar" \
  --output /dev/null --write-out '%{url_effective}' \
  --data-urlencode username=account@demo --data-urlencode 'password=Account#Dev1' \
  "$(login_form_action <<<"$form")")
assert_equal 'Back office sign-in of an account' http://localhost:5100/access-denied "${result%%\?*}"

# Sign-in of the API reference: the authorization code flow with PKCE of the public client rotamo-scalar, with the redirect
# address that Scalar uses. The code becomes a token that the gateway accepts, and an address outside the client is refused.
keycloak=http://localhost:18080/realms/rotamo/protocol/openid-connect
scalar_redirect=http://localhost:5000/scalar/
verifier=$(openssl rand -base64 48 | tr '+/' '-_' | tr -d '=\n')
challenge=$(printf '%s' "$verifier" | openssl dgst -sha256 -binary | openssl base64 -A | tr '+/' '-_' | tr -d '=')
authorize="$keycloak/auth?client_id=rotamo-scalar&response_type=code&scope=openid&state=smoke&code_challenge=$challenge&code_challenge_method=S256"
status=$(curl --silent --output /dev/null --write-out '%{http_code}' "$authorize&redirect_uri=http%3A%2F%2Fevil.test%2F")
assert_equal 'Scalar sign-in refuses a redirect address outside the client' 400 "$status"

scalar_jar=$(mktemp)
cookie_jars+=("$scalar_jar")
form=$(curl --silent --show-error --cookie-jar "$scalar_jar" --cookie "$scalar_jar" "$authorize&redirect_uri=http%3A%2F%2Flocalhost%3A5000%2Fscalar%2F")
redirect=$(curl --silent --show-error --cookie-jar "$scalar_jar" --cookie "$scalar_jar" \
  --output /dev/null --write-out '%{redirect_url}' \
  --data-urlencode username=operator@demo --data-urlencode 'password=Operator#Dev1' \
  "$(login_form_action <<<"$form")")
assert_equal 'Scalar sign-in returns to the API reference' "$scalar_redirect" "${redirect%%\?*}"
code=$(sed -n 's/.*[?&]code=\([^&]*\).*/\1/p' <<<"$redirect")
scalar_token=$(curl --fail --silent --show-error "$keycloak/token" \
  --data grant_type=authorization_code \
  --data client_id=rotamo-scalar \
  --data-urlencode "redirect_uri=$scalar_redirect" \
  --data code="$code" \
  --data code_verifier="$verifier" |
  sed -n 's/.*"access_token":"\([^"]*\)".*/\1/p')
status=$(curl --silent --output /dev/null --write-out '%{http_code}' --header "Authorization: Bearer $scalar_token" "$vehicles")
assert_equal 'Gateway vehicles with the token of the Scalar sign-in' 200 "$status"

api_key=$(curl --fail --silent --show-error \
  --header "X-Vault-Token: $(setting OPENBAO_ROOT_TOKEN)" \
  http://localhost:8200/v1/secret/data/rotamo/sample/example |
  sed -n 's/.*"api-key":"\([^"]*\)".*/\1/p')
assert_equal 'OpenBao seed secret' fake-development-key "$api_key"

rides_secret=$(curl --fail --silent --show-error \
  --header "X-Vault-Token: $(setting OPENBAO_ROOT_TOKEN)" \
  http://localhost:8200/v1/secret/data/rotamo/rides/keycloak |
  sed -n 's/.*"Keycloak:ClientSecret":"\([^"]*\)".*/\1/p')
assert_equal 'OpenBao rides client secret' "$(setting KEYCLOAK_CLIENT_RIDES_SECRET)" "$rides_secret"

rides_login=$(curl --fail --silent --show-error \
  --data "{\"role_id\":\"rotamo-rides\",\"secret_id\":\"$(setting OPENBAO_APPROLE_RIDES_SECRET_ID)\"}" \
  http://localhost:8200/v1/auth/approle/login)
rides_token=$(sed -n 's/.*"client_token":"\([^"]*\)".*/\1/p' <<<"$rides_login")

own_status=$(curl --silent --output /dev/null --write-out '%{http_code}' \
  --header "X-Vault-Token: ${rides_token}" \
  http://localhost:8200/v1/secret/data/rotamo/rides/keycloak)
assert_equal 'OpenBao rides AppRole reads its own secret' 200 "$own_status"

other_status=$(curl --silent --output /dev/null --write-out '%{http_code}' \
  --header "X-Vault-Token: ${rides_token}" \
  http://localhost:8200/v1/secret/data/rotamo/payments/keycloak)
assert_equal 'OpenBao rides AppRole is denied the payments secret' 403 "$other_status"

echo 'Smoke test passed.'
