# Back office

The screen of the operators, on port 5100 in Aspire and in Compose. It is a Blazor Web App in interactive server rendering
with no UI framework: [ADR 0027](../../docs/adr/0027-build-the-back-office-with-blazor-interactive-server-rendering-and-no-ui-framework.md).
It calls Fleet and Accounts directly, with the token of the operator who is signed in, never through the gateway.

## Projects

| Project | Content |
|---|---|
| `Rotamo.Backoffice` | The Blazor app: `Components/` (layout, shared components and pages), `Authentication/` (sign-in, token store, refresh, circuit session), `ApiClients/` (typed clients and their models), `Handlers/`, `Formatting/`, `Forms/`, `Constants/` and `wwwroot/app.css` |
| `Rotamo.Backoffice.UnitTests` | Token store, refresh, token forwarding in a circuit, sign-in events, clients and formatting; no Docker |
| `Rotamo.Backoffice.IntegrationTests` | The app in memory with a fake identity provider: who is sent to Keycloak, who is refused, who sees the pages; no Docker either |

## Pages

| Route | Page |
|---|---|
| `/` | Overview: vehicles, available, in use and accounts, the fleet by status and the newest accounts. The APIs have no route for totals, so `DashboardService` takes each count from the `totalCount` of a page of one item, filtered by status |
| `/vehicles` | List with a status filter and paging, with the photo (an icon when there is none, or when the image does not load) |
| `/vehicles/new`, `/vehicles/edit/{id}` | Register and change a vehicle |
| `/vehicles/details/{id}` | Details, maintenance in and out, upload and removal of the photo |
| `/accounts` | List with a status filter and paging |
| `/accounts/details/{id}` | Profile and photo, documents as cards (type, masked number, category, validity, scan), status history. Blocking and unblocking are buttons in the header that open a dialog asking for the reason (block) or a confirmation (unblock) |

## Sign-in and tokens

1. A request without a session is sent to Keycloak (authorization code with PKCE, client `rotamo-backoffice`).
2. When Keycloak sends the operator back, the tokens are kept in memory on the server and the cookie carries only the claims
   and a random session key. The roles come from the access token.
3. When a circuit opens, a circuit handler reads the key into a scoped `ICurrentUserSession`. The typed clients put it on
   each request, and `UserTokenHandler` turns it into the access token, renewing it with the refresh token shortly before
   it expires.
4. If the refresh token is refused, or the server restarted, the page shows "Your session expired" with a link to sign in
   again.

The client id and secret come from OpenBao (`secret/rotamo/backoffice/keycloak`). The token store is in memory, so run one
instance; a restart signs everyone out.

## Settings

| Section | Keys |
|---|---|
| `Authentication` | `MetadataAddress` (the internal address of Keycloak, set by the AppHost), `RequireHttpsMetadata`, `SessionLifetime`, `RefreshSkew` |
| `Keycloak` | `TokenEndpoint` (set by the AppHost), `ClientId` and `ClientSecret` (from OpenBao) |
| `Apis` | `Fleet` and `Accounts`, service names resolved by service discovery (`http://fleet`) |

All are validated when the app starts.

## Style

`wwwroot/app.css` has the design tokens and every class the pages use. Icons are inline SVG. A new page follows the
pages that exist: `PageTitle`, a `page-header`, then `LoadingIndicator`, `ErrorAlert` or the content, and a cancellation
token that the page cancels in `Dispose`.

## Run

```shell
aspire run -- --profile backoffice
```

Open <http://localhost:5100> and sign in as `operator@demo`. See the [runbook](../../docs/runbook/local-dev.md).
