# 27. Build the back office with Blazor interactive server rendering and no UI framework

## Status

Accepted (December 2026)

## Context

Operators need a screen to register vehicles and their photos, and to see, block and unblock accounts. The system is
.NET end to end, every API already validates a Keycloak token (ADR 0017), and the maintainer owns a back office of the same
kind (`finance-processor`) whose layout and components are the reference for this one.

Three choices had to be made:

- **How the screens run.** A single page application would add a second language, a build chain and its own token
  handling. Blazor lets the screens call the typed clients of the services in C#. Its interactive server mode keeps the
  rendering and the tokens on the server and sends only UI changes to the browser, which fits an internal tool with a handful
  of users.
- **Which components.** UI suites (MudBlazor, Radzen, Telerik, Syncfusion) bring many controls, but the commercial ones
  break ADR 0004, and every suite adds a dependency that has to be followed and upgraded. The screens here are lists,
  forms, details and a few buttons.
- **Where the token of the operator lives.** The APIs need the token of the operator, not a token of the back office
  (ADR 0017). In Blazor Server the calls run inside a circuit, after the HTTP request that signed the operator in, so
  `HttpContext` is gone, and the handlers of `IHttpClientFactory` live in a scope of their own, not in the one of the
  circuit. Keeping the tokens in the sign-in cookie (`SaveTokens`) does not help, because a circuit cannot read the cookie
  properties.

## Decision

We will build the back office as a Blazor Web App in interactive server rendering, with no UI framework.

- **Render mode.** Each page declares `InteractiveServerNoPrerender`. A page that calls an API when it loads does it once,
  with the session of its circuit, instead of twice (once prerendered, once interactive). The layout stays static, so the
  sign-out form carries a normal antiforgery token.
- **Layout and style.** One `app.css` with design tokens (custom properties), an `app-shell` with a sidebar and inline SVG
  icons, an `ErrorBoundary`, the `ReconnectModal`, and small shared components (`StatusBadge`, `Pagination`,
  `PageSizeSelector`, `LoadingIndicator`, `ErrorAlert`), the same pattern as the reference project. There is no CSS or
  component library.
- **Sign-in.** Authorization code flow with PKCE against the client `rotamo-backoffice`, with a cookie session. The role
  claims come from the access token, and only `fleet-operator` and `admin` pass the `operator` policy that every page
  requires. A forbidden operator goes to an access denied page instead of being challenged again.
- **The sign-in page is Keycloak's, with the Rotamo look.** The operator types the password in Keycloak, never in the
  back office, which keeps single sign-on with the API reference and leaves multi-factor and lockout to the identity
  provider. A login theme in `infra/keycloak/themes/rotamo` (the colors, the radius and the font of the back office, and
  the logo) makes that page look like the rest. A form in the back office that sends the password to Keycloak (the
  password grant) was rejected: it is deprecated in OAuth 2.1, puts passwords in the app and breaks single sign-on.
- **Tokens stay on the server.** After the sign-in the tokens are kept in an in-memory store, by a random session key.
  The cookie carries only the claims and that key. A cookie whose session the store does not know (after a restart, or
  when the refresh token ran out) is refused.
- **Token forwarding.** A circuit handler reads the session key of the operator when the circuit opens and keeps it in a
  scoped `ICurrentUserSession`. The typed clients are created in the scope of the circuit, so they receive that service and put the key on each
  request (`HttpRequestMessage.Options`). A message handler of the HTTP pipeline, which cannot see the circuit, reads the
  key from the request and gives the access token, renewing it with the refresh token a little before it expires. One
  call per session renews it at a time. If the refresh token is refused, the session ends and the page asks the operator to
  sign in again. A call without a session never leaves without an identity.
- **Clients.** One typed client per service (Fleet and Accounts), resolved by service discovery, with a correlation id, the
  resilience of the service defaults (an unsafe method is never retried) and options validated at start. The back office
  calls the services directly with the token of the operator; the gateway (ADR 0025) is for clients outside the system.
- **Photos.** The operator sends the vehicle photo to Fleet, which stores it in Files (ADR 0021), in the folder
  `vehicle-images`. The back office has no access to Files.

## Consequences

- The back office has no JavaScript to maintain and no UI package to upgrade. Every new control is written by hand, which
  is cheap for these screens and would stop being cheap for a data grid or a chart.
- Each open page holds a circuit in the memory of the server, and a lost connection shows the reconnect dialog. This is
  acceptable for a few operators and would not be for a public site.
- The token store is in memory, so there is one back office instance, and a restart signs every operator out. Running
  several instances needs a shared store (for example Redis, already in the system), which would be a later decision.
- Everything that decides who may do what stays in the APIs, which validate the token again. The `operator` policy of
  the back office only decides who sees the screens.
- The test of token forwarding runs the real circuit handler, scoped session, typed clients, message handler and token
  provider together, because that is where an interactive Blazor Server app breaks.
