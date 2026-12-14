---
name: new-backoffice-page
description: Add a page to the Blazor back office - typed client method, models, page, navigation, shared components and tests. Use when a story adds or changes a screen of the operators in src/Web.
---

# Add a back office page

The structure below is the one of the pages that exist. Open the closest one and copy its shape:

- a list with a filter and paging: `Components/Pages/Vehicles/VehicleList.razor`, `Accounts/AccountList.razor`;
- a detail page with actions that change state and an upload: `Vehicles/VehicleDetails.razor`;
- a detail page with a dialog and cards: `Accounts/AccountDetails.razor` (`Modal`, `DocumentCard`);
- a form: `Vehicles/VehicleCreate.razor` and `VehicleEdit.razor`, which share `Shared/VehicleForm.razor`.

Read `.claude/rules/backoffice.md` and `testing.md` first. Do not add a folder or project that the approved plan does not
name. The page calls the API that exists: if the route is missing, it is a story of the service (`new-endpoint`), and the
operator route must be public for the back office, which calls the service directly (not through the gateway).

## 1. Decide the page

- Route: lowercase and plural, `/vehicles`, `/vehicles/new`, `/vehicles/edit/{id}`, `/vehicles/details/{id:guid}`.
- Which API and which operations; which status values it filters or shows.
- What the operator sees while it loads, when it fails (`PageError`) and when the list is empty.

## 2. The typed client

In `src/Web/Rotamo.Backoffice/ApiClients/`, one type per file:

1. A method in the interface of the API (`Abstractions/IFleetApiClient.cs`, `IAccountsApiClient.cs`) with its XML
   documentation and `/// <exception cref="ApiException">`. Parameters one per line, `CancellationToken` last.
2. The implementation in `FleetApiClient.cs` or `AccountsApiClient.cs`, on `SendAsync`, `SendJsonAsync` or the upload
   overload with `HttpContent` of `BackofficeApiClient` (a `MultipartFormDataContent` for an upload, as `UploadPhotoAsync`). A query string escapes its values with `Uri.EscapeDataString`.
3. A model for the answer or the request in `Models/`, a `sealed record` that mirrors the JSON of the API
   (`PagedResponse<T>` for a paged list). An enum the API sends as text or number takes `[property: JsonConverter(typeof(StringOrNumberJsonConverter))]`.
4. A new API (not Fleet or Accounts) needs its interface, class, entry in `ApiEndpointsOptions` and `appsettings.json`,
   a line in `AddBackofficeApiClients`, and the AppHost reference with the scope of the back office client in the realm.
   That is a decision of the maintainer: ask first.

## 3. The page

In `Components/Pages/<Area>/<Page>.razor`:

1. Header: `@page`, `@rendermode RenderModes.InteractiveServerNoPrerender`, `@implements IDisposable`, `@inject` of the
   client interface (and `NavigationManager` or `TimeProvider` when used), then `<PageTitle>`.
2. A `page-header` with the `<h1>`, a line of text and the primary action as an `a.btn`.
3. For a list, a `toolbar` with the filter (`select` bound by `@onchange`), the count and `PageSizeSelector`. The filter,
   page and size are `[SupplyParameterFromQuery]` properties and `OnParametersSetAsync` reloads (the size goes through
   `PageSizeSelector.Normalize`); changing one calls
   `NavigationManager.GetUriWithQueryParameters`. When the page number is past the last page, go to the last.
4. The body, in this order: `LoadingIndicator`, `ErrorAlert` (with `OnRetry` when it makes sense), the empty state
   (`empty-state`), then the content: `data-table` with `data-label` on each cell and a `row-action` column, or `card`
   sections with a `dl.details`. Status is always `StatusBadge`; photos are `PhotoView`; `Pagination` closes a list.
5. `@code`: a `CancellationTokenSource _disposeCts` passed to every call, `_loading`, `_error` (a `PageError?`), `_busy`
   and `_message` for an action. `LoadAsync` sets `_loading`, clears the error, and catches
   `when (ErrorMessages.IsExpected(exception, _disposeCts.Token))` into `ErrorMessages.Describe` (a page that reads an upload
   also catches `IOException`, as `VehicleDetails` does). An action runs through
   one `RunAsync(action, successMessage)` that sets `_busy`, shows the message and reloads. `Dispose` cancels and
   disposes the source.
6. Show only what the status allows (`CanPutInMaintenance`), and let the API refuse the rest. A destructive action asks
   for confirmation in a `Modal`, with a form model in `Forms/` when it asks for a reason.
7. A value that is shown many times (statuses, categories) goes in `Constants/`; a date, size or document number in
   `Formatting/`. Text is in English.

## 4. Navigation and style

- A new area: a `NavLink` in `Components/Layout/MainLayout.razor`, with an inline SVG icon like the others.
- Reuse the classes of `wwwroot/app.css` (`page-header`, `card`, `btn`, `badge`, `data-table`, `toolbar`, `alert`). Add a
  class there, using the `--color-*` tokens, only when none fits. No inline style and no package.
- A part used by two pages becomes a component in `Components/Shared/`, one type per file.

## 5. Tests

Names follow `Method_WhenScenario_ShouldResult`.

- `tests/Web/Rotamo.Backoffice.UnitTests/ApiClients/ApiClientTests.cs`: the new client method with
  `RecordingHttpMessageHandler` (method, address, query, body, and the refused answers).
- The fakes in `Fakes/` (`FakeFleetApiClient`, `FakeAccountsApiClient`) get the new method; one type per file.
- Formatting, constants or a service of the page get their own test class in `Formatting/` or `Services/`.
- `tests/Web/Rotamo.Backoffice.IntegrationTests/Pages/AccessTests.cs`: add the route to the theory that sends a browser
  without a session to Keycloak.

## 6. Check

1. `dotnet build src/Web/Rotamo.Backoffice.slnx` and `dotnet test --solution src/Web/Rotamo.Backoffice.slnx`.
2. Run it: `aspire run -- --profile backoffice`, open <http://localhost:5100> and sign in as `operator@demo`. Look at the
   loading, error, empty and filled states, and at a narrow window.
3. Give the changed files to the `code-conventions-reviewer` agent.
4. Run the `verify` skill before presenting the change.
5. Update `src/Web/README.md` (the table of pages).
