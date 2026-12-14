# 26. Generate OpenAPI natively and aggregate Scalar in the gateway

## Status

Accepted (December 2026)

## Context

People need to read the API and try it with a real login, without a collection to keep in step with the code. Three
questions came up:

- **Where the documents come from.** A hand-written document drifts from the code. The OpenAPI support of ASP.NET Core
  generates the document from the endpoints, so it is always the code's.
- **Which tool shows them.** Swagger UI is no longer part of the templates. Scalar is MIT licensed (ADR 0004), reads the
  same documents and supports the OAuth2 authorization code flow with PKCE.
- **Where the tool lives.** One page per service would mean five logins and five addresses. The gateway already is the
  address that clients use.

## Decision

We will generate the OpenAPI document of each API with `Microsoft.AspNetCore.OpenApi` and serve one Scalar page, with one
document per service, from the gateway at `/scalar`.

- Each API publishes its document at `/openapi/v1.json`. The gateway reads it itself and serves it at
  `/openapi/{service}.json`, replacing the address of the service by its own, so the page calls the APIs through the
  gateway. It is not a proxy route: the gateway fetches only the services listed in `Scalar:Documents`, and Files is not
  one of them.
- The page signs the user in with the public client `rotamo-scalar` (authorization code with PKCE, no secret) against
  Keycloak. The token it receives carries the audience of every API, so the same login works for all of them.
- The reference is a tool for development: it is on when `Scalar:Enabled` is true. The gateway sets it in Development,
  and the AppHost also sets it in Compose, which runs the hosts as Production. The services publish their documents when
  they run as Development or when `OpenApi:Enabled` is true, which the AppHost sets for the same reason. A deployment that
  is not local leaves both off.

## Consequences

- The documentation cannot drift from the code, and a person can try a route with a real token in the same page.
- The documents describe the routes of the service, including the ones the gateway does not publish. Trying one of those
  from the page answers 404. The documents are not filtered yet.
- The documents of Billing and Payments join the page when those services exist, by adding them to `Scalar:Documents`.
- The redirect of the sign-in is `/scalar/`, which the `rotamo-scalar` client already allows (`/scalar/*`).
