# Accounts

Owns the profile of each person who uses Rotamo: name and e-mail, driver licence, payment methods, profile photo and
whether an operator blocked the account, with the history of every block and unblock.

The identifier of an account is the `sub` claim of the Keycloak token, so the account and the login are the same. The
profile is created from the token on the first call to `GET /api/v1/me`; Keycloak keeps the credentials and Accounts
keeps everything else.

## Projects

| Project | Content |
|---|---|
| `Rotamo.Accounts.Domain` | The `Account` entity (profile, licence, status, photo reference), the `PaymentMethod` and `AccountStatusChange` entities, the enums and the repository contracts |
| `Rotamo.Accounts.Application` | CQRS with Mediator: `Commands` and `Queries`, FluentValidation validators, and the photo services (storage, image format detection, orphan cleanup) |
| `Rotamo.Accounts.Infrastructure.Data` | EF Core context, mapping, repository and migrations |
| `Rotamo.Accounts.API` | HTTP endpoints, on port 5101, the orphan cleanup job and the composition in `Program.cs` |
| `Rotamo.Accounts.UnitTests` | Entity, handler, validator and photo service tests with in-memory fakes; no Docker needed |
| `Rotamo.Accounts.IntegrationTests` | Endpoint and storage tests against SQL Server and Azurite containers |
| `Rotamo.Accounts.TestSupport` | Sample image bytes shared by both test projects |

## Endpoints

The account of the caller, for a user with the role `rider` (audience `rotamo-accounts-api`):

| Method | Route | Errors |
|---|---|---|
| `GET` | `/api/v1/me` | 400 (token without an e-mail). Creates the account on the first call and, on later calls, takes the e-mail that the token now carries |
| `PUT` | `/api/v1/me` | 400 (name, phone), 404 (no profile yet) |
| `DELETE` | `/api/v1/me` | 404, 409 (the account is blocked: deleting it would clear the block). Removes the account and its photo |
| `PUT` | `/api/v1/me/driver-license` | 400, 404, 409 (number not 11 digits, unknown category, expired) |
| `GET` | `/api/v1/me/payment-methods` | 404. The default first; the token is never returned |
| `POST` | `/api/v1/me/payment-methods` | 400, 404, 409 (the token does not start with `tok_`, or the last digits are not four). 201; the first one of an account is the default |
| `PUT` | `/api/v1/me/payment-methods/{id}/default` | 404. 204; the previous default stops being one |
| `DELETE` | `/api/v1/me/payment-methods/{id}` | 404. 204; when it was the default, the oldest one that remains becomes the default |
| `PUT` | `/api/v1/me/photo` | 400 (not a JPEG, PNG or WebP, empty, or over 2 MB), 404 |
| `DELETE` | `/api/v1/me/photo` | 404 |

For an operator (`fleet-operator` or `admin`):

| Method | Route | Errors |
|---|---|---|
| `GET` | `/api/v1/accounts?status=&page=&pageSize=` | 400 |
| `GET` | `/api/v1/accounts/{id}` | 404 |
| `GET` | `/api/v1/accounts/{id}/status-history?page=&pageSize=` | 400, 404. Most recent first |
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

## Profile photo

- `PUT /api/v1/me/photo` takes a `multipart/form-data` field named `photo`, up to 2 MB. The format is decided by the
  first bytes of the file, never by its extension or its `Content-Type`: JPEG, PNG and WebP are accepted, anything else
  is a 400.
- The blob is `profile-photos/{accountId}/{version}.{ext}`. Each upload is a new version, the account is updated after
  the blob is written, and the previous version is deleted afterwards. If the update fails, the new blob is deleted.
- The container is private. `GET /api/v1/me` and the operator routes return `photoUrl`, a signed URL valid for five
  minutes.
- A blob that no account points at (a delete that failed, a crash between the two writes) is an orphan. A job in the API
  deletes the orphans older than one hour (`Photos:OrphanGracePeriod`), once a minute after the service starts and then
  every six hours (`Photos:CleanupInterval`). Both settings are validated at startup.
- Deleting the account deletes the photo (LGPD: the photo is personal data). There is no resizing on the server, so no
  image library is needed.

## Blocking and status history

An operator blocks an account with a reason. `Account.Status` is the current value; every block and unblock also adds an
`AccountStatusChange` (action, reason, the `sub` of the operator and when) that is only ever inserted, never changed. The
account and the entry are saved in one transaction. Blocking, unblocking and blocking again leaves three entries. Rides asks `GET /api/v1/accounts/{id}/status` before it starts a ride and
refuses a blocked account with 403; if Accounts does not answer, the start is refused with 503
([ADR 0019](../../../docs/adr/0019-check-the-account-status-synchronously-before-a-ride-starts.md)).

## Payment methods

An account has several payment methods and exactly one is the default; the database enforces it with a filtered unique
index. Only the gateway token and what is needed to show it are kept. Payments reads the default one through the service
route. The decision to keep them in Accounts until the Payments service exists is in
[ADR 0020](../../../docs/adr/0020-keep-the-payment-method-in-accounts-until-payments-exists.md).

## Dependencies

- **Keycloak**: the audience `rotamo-accounts-api` and the scopes above. The client secret of `rotamo-accounts` comes
  from OpenBao.
- **Azurite** (Azure Blob Storage): the `profile-photos` container, through `IStorageProvider`. The signed URLs use
  `Photos:PublicBlobEndpoint` when the address of the storage differs between the service and its clients, as in Compose.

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
