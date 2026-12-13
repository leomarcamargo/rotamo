#!/bin/sh
# Seeds a fresh OpenBao dev server: KV v2 at secret/, one policy and one AppRole per service that read only
# secret/rotamo/<service>/*, the Keycloak client secret of each client at secret/rotamo/<client>/keycloak, a sample policy
# and AppRole, and a fake secret. The client secrets and the AppRole secret ids come from Aspire parameters: the same
# values go to the Keycloak realm import (client secrets) and to the service that logs in (secret ids), so the only secret
# a service receives outside the vault is its own secret id. The role id is not secret and is fixed at rotamo-<client>.
# Running it again is safe. # The fake sample secret is written last: the Compose healthcheck reads it as the signal that the seed finished.
set -eu

export BAO_ADDR="${BAO_ADDR:-http://127.0.0.1:8200}"
export BAO_TOKEN="${BAO_DEV_ROOT_TOKEN_ID}"

until bao status >/dev/null 2>&1; do
  sleep 0.5
done

# Dev mode already mounts a KV v2 engine at secret/; enable it only when it is missing.
if ! bao secrets list -format=json | grep -q '"secret/"'; then
  bao secrets enable -path=secret -version=2 kv
fi

bao policy write rotamo-sample - <<'POLICY'
path "secret/data/rotamo/sample/*" {
  capabilities = ["read"]
}
path "secret/metadata/rotamo/sample/*" {
  capabilities = ["list", "read"]
}
POLICY

if ! bao auth list -format=json | grep -q '"approle/"'; then
  bao auth enable approle
fi

bao write auth/approle/role/rotamo-sample \
  token_policies=rotamo-sample \
  token_ttl=1h \
  token_max_ttl=4h

for client in accounts files fleet rides billing payments notifications simulator backoffice; do
  upper="$(echo "${client}" | tr '[:lower:]' '[:upper:]')"
  variable="KEYCLOAK_CLIENT_${upper}_SECRET"
  eval "client_secret=\"\${${variable}:?${variable} must be set}\""
  variable="OPENBAO_APPROLE_${upper}_SECRET_ID"
  eval "approle_secret_id=\"\${${variable}:?${variable} must be set}\""

  bao kv put "secret/rotamo/${client}/keycloak" \
    Keycloak:ClientId="rotamo-${client}" \
    Keycloak:ClientSecret="${client_secret}"

  # The policy reads only the secrets of this service, so a service cannot read the secrets of another.
  bao policy write "rotamo-${client}" - <<POLICY
path "secret/data/rotamo/${client}/*" {
  capabilities = ["read"]
}
path "secret/metadata/rotamo/${client}/*" {
  capabilities = ["list", "read"]
}
POLICY

  bao write "auth/approle/role/rotamo-${client}" \
    token_policies="rotamo-${client}" \
    token_ttl=1h \
    token_max_ttl=4h
  bao write "auth/approle/role/rotamo-${client}/role-id" role_id="rotamo-${client}"

  # A secret id can be registered once, so a second run of the seed registers it only when it is missing.
  if ! bao write -format=json "auth/approle/role/rotamo-${client}/secret-id/lookup" secret_id="${approle_secret_id}" |
    grep -q '"secret_id_accessor"'; then
    bao write "auth/approle/role/rotamo-${client}/custom-secret-id" secret_id="${approle_secret_id}"
  fi
done

bao kv put secret/rotamo/sample/example \
  api-key=fake-development-key \
  note="Fictitious secret seeded for local development"

echo "OpenBao seed complete"
