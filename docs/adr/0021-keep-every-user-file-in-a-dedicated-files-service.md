# 21. Keep every user file in a dedicated Files service

## Status

Accepted (December 2026)

## Context

Accounts stores the profile photo itself: it checks the first bytes, writes the blob, deletes the previous version, signs
the read URL and removes orphans. The same work is coming back for the scan of the driver licence, the photo of a vehicle
in the back office and the receipts of later releases. Three options were considered:

- **Each service stores its own files.** Nothing new to run, but every service repeats the validation of the format, the
  size limit, the signed URLs and the cleanup of orphans, and each one gets them slightly different. A bug in one of them
  (a format accepted by its extension, a blob left behind) is fixed in one place only.
- **A shared library with the storage code.** One copy of the code, but the rules of each folder (who may write, which
  formats) would still live in the services, and the deletion of an account would need every service to remember its own
  files.
- **A dedicated service.** One place for the validation, the policy of each folder, the signed URLs and the lifecycle,
  at the cost of one more service and one more call on every upload.

## Decision

We will keep every user file in a dedicated Files service.

- Files owns the records (`StoredFile`, table `Files` in `files-db`) and the blob containers, one private container per
  folder. A record holds what the file is (folder, original name, content type, size, SHA-256, status, owner and the
  client that uploaded it) and never an address: a signed read URL of a few minutes is created when someone asks.
- The format comes from the first bytes of the file, never from the extension or the declared media type. The size limit
  and the accepted formats belong to the folder.
- The folders are configuration, not code: each one lists its formats, its size limit and the clients that may write
  it. A client reads, confirms and deletes only the folders it may write, and a file of another folder is not shown to it.
- An upload is `Pending` and expires unless its owner confirms it. A job deletes the pending files that expired and the
  blobs that have no record, so neither an upload that was never used nor a crash between the two writes leaves
  anything behind.
- The owner is an opaque identifier: Files does not know whether it is an account or a vehicle.
- The API is internal. The gateway publishes no route to it; the files of a user reach the user through the routes of the
  service that owns the owner. Callers use the client credentials flow with the audience `rotamo-files-api` and the
  scopes `files.write`, `files.read` and `files.delete` (ADR 0017).

## Consequences

- Validation, signed URLs and cleanup exist once. A new kind of file is a new folder in the configuration of Files and a
  line in the realm for the client that writes it.
- Every upload crosses one more service. A service that depends on Files has to decide what an outage means: the profile
  photo must not break `GET /api/v1/me`, so Accounts will show no photo and refuse the upload with 503 (story #97).
- The deletion of an account removes its files with one call per folder, instead of asking every service.
- Files holds records of other services' data. It never interprets them, but the owner id of a deleted account has to be
  removed by the service that owns it (`DELETE /api/v1/files?ownerId=&folder=`).
- Until Accounts moves to it (#97), the photo code stays in Accounts and is duplicated in Files. That is temporary: #97
  removes the photo service, the orphan cleanup and the format detector from Accounts.
