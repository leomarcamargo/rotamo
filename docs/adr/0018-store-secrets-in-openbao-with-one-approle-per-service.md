# 18. Store secrets in OpenBao instead of HashiCorp Vault or an emulated Key Vault, with one AppRole per service

## Status

Accepted (December 2026)

## Context

Each service needs secrets: at least the secret of its Keycloak client (ADR 0017), later connection strings and provider
keys. Keeping them in user secrets or environment variables works for one service on one machine, but it gives no
isolation: whatever can read the configuration of one service can read all of it, and nothing records who read what.

The alternatives were:

- HashiCorp Vault. It has the model we want, but its license is the Business Source License, which ADR 0004 does not
  accept.
- An emulated Azure Key Vault. No maintained emulator is permissively licensed, and its access model (one identity per
  application) would have to be rebuilt by hand.
- OpenBao, the open source fork of Vault (MPL 2.0). The API and the AppRole method are the same, VaultSharp talks to it
  unchanged, and the dev mode starts in seconds with plain HTTP.

## Decision

We will run OpenBao as a project image (`infra/openbao`) in dev mode, in memory, and seed it on every start. The seed
writes one KV v2 policy and one AppRole per service, named `rotamo-<service>`. The policy allows only reading
`secret/rotamo/<service>/*`, so a service cannot read the secrets of another. The Keycloak client secret of each service
is stored at `secret/rotamo/<service>/keycloak`.

The role id is fixed (`rotamo-<service>`) and is not a secret. The secret id is an Aspire parameter
(`openbao-approle-<service>-secret-id`): the same value goes to the seed, which registers it as a custom secret id, and to
the service, which logs in with it. It is the single secret zero a service receives from the platform. A service that
runs in the AppHost also receives `Vault:Enabled`, `Vault:Address` and `Vault:Paths`, and loads `secret/rotamo/<service>/keycloak`
through the Vault configuration source of the building blocks. The keys of that secret are `Keycloak:ClientId` and
`Keycloak:ClientSecret`, so they bind as a configuration section. The AppRole can read the whole prefix of its service,
but a secret reaches the configuration only when its path is listed in `Vault:Paths`. The first load is tried up to 30
times, one second apart, and a failure of all of them stops the start.

Integration tests start the project image and check, with the HTTP API, that each AppRole reads its own secret and gets
403 for the secret of every other service, including `secret/rotamo/payments/*` for Rides.

## Consequences

Cross-service secret reads are denied by the vault, not by convention in the code. Adding a service means adding it to
the client list, which the `ClientListTests` consistency test checks across the realm, the AppHost, the seed, the
development parameters and the Compose example.

The development secret ids are public, as are the other development values, and the dev server keeps nothing between
runs. A production setup would need an unsealed, persistent server and a way to deliver the secret id that is not an
environment variable, such as response wrapping; this repository does not cover it. The seed registers a secret id at
the time it starts, so a service started before the seed ends cannot log in yet. The Compose healthcheck reads the last
secret the seed writes and services wait for it; under `aspire run` the retries of the first load cover the gap. Running
the seed again is safe: it registers a secret id only when it is missing.
