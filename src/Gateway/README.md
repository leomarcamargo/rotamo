# Gateway

The only entry point for clients outside the system, on port 5000 in Aspire and in Compose. It is built on YARP, keeps
no state and has no business rule: it decides what is public, refuses what is not valid and passes the rest to the
service. See [ADR 0025](../../docs/adr/0025-expose-the-system-through-a-yarp-gateway-that-publishes-only-public-routes.md)
and [ADR 0026](../../docs/adr/0026-generate-openapi-natively-and-aggregate-scalar-in-the-gateway.md).

## Projects

| Project | Content |
|---|---|
| `Rotamo.Gateway.API` | The composition in `Program.cs`, the routes and clusters in `appsettings.json`, the middlewares (`Middlewares/`), the rate limiter (`RateLimiting/`), the options (`Options/`) and the OpenAPI documents (`Endpoints/`) |
| `Rotamo.Gateway.UnitTests` | Correlation id and rate limiter, no Docker |
| `Rotamo.Gateway.IntegrationTests` | The gateway in memory with a fake behind it: public and internal routes, tokens, size, rate limit, CORS, correlation id and the reference; no Docker either |

## Routes

Each route is a line in `ReverseProxy:Routes` of `appsettings.json` and goes to the cluster of its service
(`http://accounts`, `http://fleet`, `http://rides`, resolved by service discovery). The list is an allow-list: a path that
is not listed answers 404.

| Service | Public paths |
|---|---|
| Rides | `/api/v1/rides/**` |
| Accounts | `/api/v1/me/**`, `/api/v1/accounts`, `/api/v1/accounts/{id}` and `/api/v1/accounts/{id}/` with `status-history`, `documents`, `block` or `unblock` |
| Fleet | `/api/v1/vehicles`, `/api/v1/vehicles/{id}` and `/api/v1/vehicles/{id}/` with `status` or `maintenance` |

Not published: Files, the reservations and the telemetry of Fleet, the `payment-method`, `contact` and `status` of an account
(they are for other services), `/ops/*` and the `/health` of a service. The gateway answers its own `/health` and `/alive`.

A new public route is a new entry in `appsettings.json` and a case in `PublicRouteTests`.

## Edge policies

| Policy | Behaviour | Settings |
|---|---|---|
| Authentication | 401 without a valid token: signature, issuer, lifetime and the audience of Accounts, Fleet or Rides. Roles, scopes and the owner are checked by the API | `Authentication:Audiences` |
| Rate limit | A window per signed-in user (`sub`) and a window per address, both on every request: 429 with `Retry-After`. `/health` and `/alive` are exempt | `Gateway:RateLimiting` (120 per user and 300 per address, per minute) |
| Request size | 413 when the declared body is larger than the limit of the route; the photo is 2 MB and the licence scan 5 MB, both plus 64 KB of framing, and the rest 1 MB | `Gateway:RequestLimits`, `Metadata` of each route |
| CORS | No origin by default; Development allows `http://localhost:5000` and `http://localhost:5100` (the back office) | `Gateway:Cors:AllowedOrigins` |
| Correlation id | `X-Correlation-Id` is kept when it has letters, digits, `-` or `_` (up to 64), created otherwise, sent to the service and returned | |

The limits are counted by each copy of the gateway.

## API reference

When `Scalar:Enabled` is true (Development, and Compose through the AppHost) the gateway serves:

- `/scalar` with one page per service (Accounts, Fleet and Rides);
- `/openapi/{service}.json`, the document of the service with the address of the gateway as its server.

The page signs in with the public client `rotamo-scalar` (authorization code with PKCE; redirect `http://localhost:5000/scalar/`)
and sends the token of the user to the APIs through the gateway. Seeded users are in the runbook
([Keycloak realm](../../docs/runbook/local-dev.md#keycloak-realm-rotamo)). The documents list every route of the service,
including the ones the gateway does not publish, which answer 404 from the page.

## Run

```shell
aspire run -- --profile gateway
```

The profile starts Files, Accounts, Fleet and Rides with it. Then open <http://localhost:5000/scalar>.

## Test

```shell
dotnet test --solution src/Gateway/Rotamo.Gateway.slnx
```
