---
paths:
  - "src/Web/**"
---

# Back office

A Blazor Web App in interactive server rendering with no UI framework (ADR 0027). References: `src/Web/README.md`, the
pages `VehicleList`, `VehicleDetails` and `AccountDetails`, and the skill `new-backoffice-page`.

## Identity and calls

- The operator signs in with Keycloak (`rotamo-backoffice`); only `fleet-operator` and `admin` pass. The tokens stay on
  the server in `IUserTokenStore`; the cookie holds the claims and a session key. Never put a token in the cookie, in a
  component or in a log.
- The back office calls the services directly with the token of the operator, never through the gateway and never Files.
- A call goes through a typed client: an interface in `ApiClients/Abstractions`, the class on `BackofficeApiClient`, the
  models in `ApiClients/Models` and the registration in `AddBackofficeApiClients` (service discovery, `CorrelationIdHandler`,
  `UserTokenHandler`). A page never builds an `HttpClient`. An unsafe method is never retried.
- A refused call is an `ApiException`. Pages show it with `ErrorMessages.Describe`; a refused refresh token is a
  `PageError` with `SessionExpired`, which `ErrorAlert` turns into a link to sign in again.

## Pages

- `@rendermode RenderModes.InteractiveServerNoPrerender`, `@implements IDisposable` and a `CancellationTokenSource` that
  `Dispose` cancels and every client call receives.
- The body is `LoadingIndicator`, then `ErrorAlert`, then the content. Catch only
  `ErrorMessages.IsExpected(exception, _disposeCts.Token)`.
- Pages live in `Components/Pages/<Area>/`, shared pieces in `Components/Shared/`. A filter or page number is a query
  parameter (`SupplyParameterFromQuery`), not component state. Status values come from `Constants/`.
- A form has a model in `Forms/` with data annotations; values shown to the operator come from `Formatting/`.
- No business rule in a page: the API decides, the page shows what it answered.

## Style

- Only the tokens and classes of `wwwroot/app.css`. Add a class there when no existing one fits; no inline style, no CSS
  framework. Icons are inline SVG. A new area gets a `NavLink` in `MainLayout`.

## Tests

- `tests/Web/Rotamo.Backoffice.UnitTests`: clients (`ApiClientTests`), formatting and services, with fakes in `Fakes/`;
  no Docker. A new client method is added to the fakes too.
- `tests/Web/Rotamo.Backoffice.IntegrationTests`: the app in memory with a fake identity provider. A new route is added
  to `AccessTests` (no session goes to Keycloak, an account is refused).
- The settings the app needs are validated at start (`ValidateOnStart`).
