# Accounts

Owns the profile of each person who uses Rotamo: name and e-mail, documents (the driver licence first), payment methods,
the reference to the profile photo and whether an operator blocked the account, with the history of every block and
unblock. It keeps no file: the photo and the scans of the documents are in the [Files service](../Files/README.md).

The identifier of an account is the `sub` claim of the Keycloak token, so the account and the login are the same. The
profile is created from the token on the first call to `GET /api/v1/me`; Keycloak keeps the credentials and Accounts
keeps everything else.

## Projects

| Project | Content |
|---|---|
| `Rotamo.Accounts.Domain` | The `Account` entity (profile, status, photo file id), the generic `Document` with its `DocumentParameter` rows, the `PaymentMethod` and `AccountStatusChange` entities, the enums and the repository contracts |
| `Rotamo.Accounts.Application` | CQRS with Mediator: `Commands` and `Queries`, FluentValidation validators, the client of Files (`Clients/Files`) and the service that reads signed URLs without failing the request |
| `Rotamo.Accounts.Infrastructure.Data` | EF Core context, mapping, repository and migrations |
| `Rotamo.Accounts.API` | HTTP endpoints, on port 5101, and the composition in `Program.cs` |
| `Rotamo.Accounts.UnitTests` | Entity, handler, validator and service tests with in-memory fakes; no Docker needed |
| `Rotamo.Accounts.IntegrationTests` | Endpoint tests against a SQL Server container, with the Files service faked behind the real client |
| `Rotamo.Accounts.TestSupport` | Sample image bytes and the in-memory Files client shared by both test projects |

## Endpoints

The account of the caller, for a user with the role `account` (audience `rotamo-accounts-api`):

| Method | Route | Errors |
|---|---|---|
| `GET` | `/api/v1/me` | 400 (token without an e-mail). Creates the account on the first call and, on later calls, takes the e-mail that the token now carries |
| `PUT` | `/api/v1/me` | 400 (name, phone), 404 (no profile yet) |
| `DELETE` | `/api/v1/me` | 404, 409 (the account is blocked: deleting it would clear the block). Deletes its files in Files first (503 when Files does not answer), then removes the account and its documents. The status history stays ([ADR 0024](../../../docs/adr/0024-keep-the-status-history-when-an-account-is-deleted.md)) |
| `GET` | `/api/v1/me/documents` | 404. The current documents and the history, most recent first |
| `PUT` | `/api/v1/me/documents/driver-license` | 400, 404, 409 (number not 11 digits, unknown category, expired), 503 (Files does not answer and there is a scan). `multipart/form-data`: `number`, `category`, `expiresOn` and an optional `scan` (JPEG, PNG, WebP or PDF, up to 5 MB). Replaces the current licence, which is kept as history |
| `GET` | `/api/v1/me/payment-methods` | 404. The default first; the token is never returned |
| `POST` | `/api/v1/me/payment-methods` | 400, 404, 409 (the token does not start with `tok_`, or the last digits are not four). 201; the first one of an account is the default |
| `PUT` | `/api/v1/me/payment-methods/{id}/default` | 404. 204; the previous default stops being one |
| `DELETE` | `/api/v1/me/payment-methods/{id}` | 404. 204; when it was the default, the oldest one that remains becomes the default |
| `PUT` | `/api/v1/me/photo` | 400 (not a JPEG, PNG or WebP, empty, or over 2 MB), 404, 503 (Files does not answer) |
| `DELETE` | `/api/v1/me/photo` | 404, 503 (Files does not answer) |

For an operator (`fleet-operator` or `admin`):

| Method | Route | Errors |
|---|---|---|
| `GET` | `/api/v1/accounts?status=&page=&pageSize=` | 400 |
| `GET` | `/api/v1/accounts/{id}` | 404 |
| `GET` | `/api/v1/accounts/{id}/status-history?page=&pageSize=` | 400, 404. Most recent first |
| `GET` | `/api/v1/accounts/{id}/documents` | 404. Same body as `/api/v1/me/documents` |
| `POST` | `/api/v1/accounts/{id}/block` | 400 (no reason), 404, 409 (already blocked) |
| `POST` | `/api/v1/accounts/{id}/unblock` | 404, 409 (not blocked) |

For other services, with the token of their own client (client credentials). Each route needs a scope and, in the token,
the client that is allowed to use it, so a user token or a token of another service gets 403:

| Method | Route | Scope | Client |
|---|---|---|---|
| `GET` | `/api/v1/accounts/{id}/payment-method` | `accounts.payment-methods.read` | `rotamo-payments` (answers the default payment method) |
| `GET` | `/api/v1/accounts/{id}/contact` | `accounts.contacts.read` | `rotamo-notifications` |
| `GET` | `/api/v1/accounts/{id}/status` | `accounts.status.read` | `rotamo-rides` |

The status route answers 200 for an account it does not know, with `exists: false` and `status: null`, so a caller can
tell an unknown account from a route that is not there (a 404).

Every route answers 401 without a valid token and 403 for another role, scope or client. Errors are ProblemDetails.

## Profile photo and documents

Accounts keeps no file. It calls the Files service with its own client `rotamo-accounts` and the scopes `files.write`,
`files.read` and `files.delete` ([ADR 0021](../../../docs/adr/0021-keep-every-user-file-in-a-dedicated-files-service.md)),
through the client in `Clients/Files`, and keeps only the id of the file.

- `PUT /api/v1/me/photo` takes a `multipart/form-data` field named `photo`, up to 2 MB, and sends it to the folder
  `profile-photos`. Files decides the format from the first bytes, never from the extension or the declared type: JPEG,
  PNG and WebP are accepted, anything else is a 400. The file is confirmed before the account points at it, and the
  previous photo is deleted afterwards. If the confirmation or the save fails, the new file is deleted.
- `PUT /api/v1/me/documents/driver-license` sends the optional scan to the folder `driver-licenses`.
- `GET /api/v1/me` and the document routes return `photoUrl` and `scanUrl`, signed URLs valid for five minutes. A page
  of accounts or a list of documents asks Files for all the URLs in one call.
- When Files does not answer, a read still answers 200 without the URLs, and an upload, a photo removal or the deletion
  of the account is refused with 503, so nothing is half done.
- Deleting the account deletes the photo and the scans in Files first (LGPD: they are personal data).
- A photo that a new one replaces is queued in the `FileDeletions` table in the same save that changes the account, and
  deleted right away. If Files does not answer, a job in the API retries it every `FileDeletions:RetryInterval`
  (15 minutes by default, `FileDeletions:BatchSize` files at a time) until Files has deleted it.
- The size limits of the photo and of the scan repeat the policy of the folders in Files; a test compares them with the
  configuration of Files.

A document is generic: the type, the number and the scan are columns, and what only some kinds have (the category and the
last day of a driver licence) is a `DocumentParameter` with a key and a value. A renewal is a new document and the
previous one stays as history; a filtered unique index allows one current document of each type
([ADR 0023](../../../docs/adr/0023-model-account-documents-as-a-generic-document-with-parameters.md)).

## Blocking and status history

An operator blocks an account with a reason. `Account.Status` is the current value; every block and unblock also adds an
`AccountStatusChange` (action, reason, the `sub` of the operator and when) that is only ever inserted, never changed. The
account and the entry are saved in one transaction. Blocking, unblocking and blocking again leaves three entries. Rides asks `GET /api/v1/accounts/{id}/status` before it starts a ride and
refuses a blocked account with 403; if Accounts does not answer, the start is refused with 503
([ADR 0019](../../../docs/adr/0019-check-the-account-status-synchronously-before-a-ride-starts.md)).

## Payment methods

An account has several payment methods and exactly one is the default; the database enforces it with a filtered unique
index. Adding and removing take a lock per account (`sp_getapplock`), so a removal that runs at the same time as an
addition can never leave an account with payment methods and no default. The same token cannot be added twice to an
account, and an account holds at most five (counted under that lock). Choosing the default takes the same lock. Only the gateway token and what is needed to show it are kept. Payments reads the default one through the service
route. The decision to keep them in Accounts until the Payments service exists is in
[ADR 0020](../../../docs/adr/0020-keep-the-payment-method-in-accounts-until-payments-exists.md).

## Dependencies

- **Keycloak**: the audience `rotamo-accounts-api` and the scopes above. The client secret of `rotamo-accounts` comes
  from OpenBao.
- **Files**: the folders `profile-photos` and `driver-licenses`, with the scopes above. The address is `http://files`,
  resolved by Aspire.

## Database

`accounts-db`, accessed with the `accounts` login. `Rotamo.Setup` applies the migrations; the API never does. To add one:

```shell
dotnet ef migrations add <Name> --project src/Services/Accounts/Rotamo.Accounts.Infrastructure.Data --startup-project src/Services/Accounts/Rotamo.Accounts.Infrastructure.Data --output-dir Migrations
```

## Run

Docker must be running. The `accounts` profile starts Accounts and the infrastructure it needs:

```shell
aspire run -- --profile accounts
```

In Visual Studio, open `Rotamo.Accounts.slnx` and choose the `accounts` startup profile. Details in
[local development](../../../docs/runbook/local-dev.md#run-profiles).

## Tests

Docker must be running.

```shell
dotnet test --solution src/Services/Accounts/Rotamo.Accounts.slnx
```
