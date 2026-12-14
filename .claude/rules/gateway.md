---
paths:
  - "src/Gateway/**"
---

# Gateway

The only entry point for external clients, built on YARP. It routes and applies edge policies; it has no business rule,
no database and no state. References: `src/Gateway/README.md`, ADR 0025 and ADR 0026.

## Routes

- Public routes are an allow-list in `ReverseProxy:Routes` of `appsettings.json`, resolved by service discovery. A path
  that is not listed answers 404. A catch-all prefix (`/api/v1/me/**`, `/api/v1/rides/**`) is allowed only when every
  route under it is public. Never publish one such as `/api/v1/accounts/**`: it would also publish the routes that only
  services may call.
- Not published: Files, the reservations and telemetry of Fleet, the `payment-method`, `contact` and `status` routes under
  `/api/v1/accounts/{id}` (the account's own `/api/v1/me/payment-methods` is public), `/ops/*` and the `/health` of a
  service. Say so in the README when the list changes.
- A new public route needs a case in `PublicRouteTests`, and an internal route keeps a 404 case even with a valid token.
  The route also needs its row in the authorization matrix of the service that owns it
  (`*AuthorizationMatrixTests`): the gateway never replaces the checks of the API.

## Edge policies

- The gateway checks the token (signature, issuer, lifetime and one published audience, `Authentication:Audiences`) and
  the API checks it again with its own audience. Roles, scopes and the owner stay in the API.
- Rate limit per user and per address (429 with `Retry-After`), size limit per route (413) and CORS from configuration
  (`Gateway:RateLimiting`, `Gateway:RequestLimits`, `Gateway:Cors`). A new upload route sets its own limit; the default
  is 1 MB.
- Do not trust `X-Forwarded-For`: a client could choose its own address. The correlation id is kept when valid, created
  otherwise, and sent to the service.
- Scalar and the OpenAPI documents are for development and Compose (`Scalar:Enabled`); they are not part of the
  architecture.

## Code

- Cross-cutting behaviour goes in `Middlewares/` or `RateLimiting/`, settings in `Options/` validated at start. Do not
  copy a business type from a service; the gateway references no service project.

## Tests

- `tests/Gateway/Rotamo.Gateway.IntegrationTests`: the gateway in memory with a fake behind it (`FakeBackendHandler`);
  no Docker. Unit tests cover the middleware and the limiter.
