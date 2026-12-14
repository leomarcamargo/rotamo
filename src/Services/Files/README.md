# Files

Keeps the files of every other service: it validates them by their first bytes, applies the policy of each folder,
signs short read URLs and removes what nobody confirmed. It is internal: the gateway has no route to it, and the files
of a user reach the user through the routes of the service that owns them
([ADR 0021](../../../docs/adr/0021-keep-every-user-file-in-a-dedicated-files-service.md)).

A file is described by a `StoredFile` record (folder, blob name, original name, the content type detected from the bytes,
size, SHA-256, status, owner, uploading client and times). The record never holds an address: a signed URL is created when
someone asks for it.

## Projects

| Project | Content |
|---|---|
| `Rotamo.Files.Domain` | The `StoredFile` entity with its lifecycle, the `FileStatus` enum and the repository contract |
| `Rotamo.Files.Application` | CQRS with Mediator: `Commands` and `Queries`, FluentValidation validators, the folder policies, the format detector, the blob service and the cleanup |
| `Rotamo.Files.Infrastructure.Data` | EF Core context, mapping, repository and migrations |
| `Rotamo.Files.API` | HTTP endpoints, on port 5106, the cleanup job and the composition in `Program.cs` |
| `Rotamo.Files.UnitTests` | Entity, handler, validator, policy and cleanup tests with in-memory fakes; no Docker needed |
| `Rotamo.Files.IntegrationTests` | Endpoint, storage and cleanup tests against SQL Server and Azurite containers |
| `Rotamo.Files.TestSupport` | Sample file bytes and the folder settings shared by both test projects |

## Folders

A folder is a private blob container with a policy, set in the `Files:Folders` section of `appsettings.json`:

| Folder | Formats | Largest file | Clients that may write |
|---|---|---|---|
| `profile-photos` | JPEG, PNG, WebP | 2 MB | `rotamo-accounts` |
| `driver-licenses` | JPEG, PNG, WebP, PDF | 5 MB | `rotamo-accounts` |
| `vehicle-images` | JPEG, PNG, WebP | 2 MB | `rotamo-fleet` |

The settings are validated when the service starts: an unknown format, a folder name that is not a valid container name,
a folder with no writer or a limit above 10 MB stops it. A new folder is a new entry here, plus the scopes of its client
in the Keycloak realm.

A client reads, confirms and deletes only the folders it may write. Asking for another one is a 403, and a batch of
signed URLs leaves such files out instead of saying whether they exist.

## Endpoints

Only services call them, with the token of their own client (audience `rotamo-files-api`). Every route answers 401
without a valid token and 403 for a missing scope or a folder the client may not use. Errors are ProblemDetails.

| Method | Route | Scope | Errors |
|---|---|---|---|
| `POST` | `/api/v1/files` | `files.write` | 400 (unknown folder, not an accepted format, empty or over the limit of the folder), 503 (storage down). `multipart/form-data` with `folder`, `ownerId` and `file`; 201 with the metadata, the file is `Pending` |
| `GET` | `/api/v1/files/{id}` | `files.read` | 404 (unknown or deleted) |
| `POST` | `/api/v1/files/urls` | `files.read` | 400 (none or more than 100 ids). Body `{ "fileIds": [] }`; returns a signed URL for each file that exists and may be read, in no particular order |
| `PUT` | `/api/v1/files/{id}/confirmation` | `files.write` | 404, 409 (deleted, or the time to confirm is over). Confirming an active file again changes nothing |
| `DELETE` | `/api/v1/files/{id}` | `files.delete` | 404, 503 (storage down). Deleting a deleted file again is a 204 |
| `DELETE` | `/api/v1/files?ownerId=&folder=` | `files.delete` | 400, 503. Deletes what an owner has in a folder, for the deletion of an account (LGPD) |

## Format, size and hash

- The format is decided by the first bytes: JPEG, PNG, WebP and PDF. The extension and the `Content-Type` that the client
  sends are never used, so an executable named `photo.jpg` is a 400.
- The stored content type and the blob extension come from the detected format.
- The limit is the one of the folder, checked after the policy and before anything is stored. The route also limits the
  whole body to 10 MB plus the multipart framing, so Kestrel answers 413 before it reads a larger body.
- The SHA-256 is computed over the stream while it is read, never from a copy in memory.
- The blob is `{folder}/{ownerId}/{id}.{ext}`; the file name that the client sends is kept only as metadata, without any
  directory part.

## Lifecycle

```mermaid
stateDiagram-v2
    [*] --> Pending: upload
    Pending --> Active: confirmation
    Pending --> Deleted: time over (cleanup) or delete
    Active --> Deleted: delete
```

- An upload is `Pending` and expires `Files:PendingLifetime` after it is stored (one hour by default). The service that
  asked for the upload confirms it once something points at the file.
- A job in the API runs a minute after the service starts and then every `Files:CleanupInterval` (15 minutes). It deletes
  the blob and marks as `Deleted` each pending file whose time is over; if the storage does not answer the file stays
  expired and the next run tries again.
- The same run deletes every blob that has no record and is older than `Files:OrphanGracePeriod` (one hour), such as the
  one left by a crash between writing the blob and saving the record. The record is saved after the blob and the blob is
  deleted if saving fails, so this is the last safety net, not the usual path.
- A deleted file keeps its row as a record; its blob is gone.

## Dependencies

- **Keycloak**: the audience `rotamo-files-api` and the scopes `files.write`, `files.read` and `files.delete`. Today only
  `rotamo-accounts` may ask for them. The secret of `rotamo-files` comes from OpenBao.
- **Azurite** (Azure Blob Storage): one container per folder, through `IStorageProvider`. The signed URLs use
  `Files:PublicBlobEndpoint` when the address of the storage differs between the service and its clients, as in Compose.

## Database

`files-db`, accessed with the `files` login. `Rotamo.Setup` applies the migrations; the API never does. To add one:

```shell
dotnet ef migrations add <Name> --project src/Services/Files/Rotamo.Files.Infrastructure.Data --startup-project src/Services/Files/Rotamo.Files.Infrastructure.Data --output-dir Migrations
```

## Run

Docker must be running. The `files` profile starts Files and the infrastructure it needs:

```shell
aspire run -- --profile files
```

In Visual Studio, open `Rotamo.Files.slnx` and choose the `files` startup profile. Details in
[local development](../../../docs/runbook/local-dev.md#run-profiles). The requests of the routes above are in
[Rotamo.Files.API.http](Rotamo.Files.API/Rotamo.Files.API.http).

## Tests

```shell
dotnet test --solution src/Services/Files/Rotamo.Files.slnx
```

The unit tests need no Docker. The integration tests start SQL Server and Azurite with Testcontainers, so Docker must be
running; they apply the migrations themselves.
