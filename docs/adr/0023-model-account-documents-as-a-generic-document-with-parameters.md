# 23. Model account documents as a generic document with parameters

## Status

Accepted (December 2026)

## Context

The first version kept the driver licence inside the account row, and the photo as a blob that Accounts wrote itself.
Rotamo will need more documents (an identity document, a proof of address), and every kind has some data of its own: a
licence has a category and a last day of validity, an identity document has neither.

Two shapes were considered:

- One entity or table per kind of document, with its own columns. Each new kind is a migration and a new set of
  endpoints.
- One generic document with the fields every kind has, and the rest as parameters (key and value) in a child table. This
  is how the UCorp project models its documents.

The scan of a document is a file, and files live in the Files service (ADR 0021), not in Accounts.

## Decision

We will model every document of an account as one generic `Document`, with its extra data as `DocumentParameter` rows.

- `Document` has the account, the type (`DriverLicense` first), the number, the id of the scan in Files (optional), when
  it was submitted and when it was superseded. It carries no column that belongs to one kind.
- What belongs to one kind is a parameter, named by a constant (`DriverLicenseCategory`, `DriverLicenseExpirationDate`).
  A new kind of document adds a type, its constants and its rules, and no column.
- A renewal is a new document. The previous one is kept and marked as superseded, so the history is never lost. A
  filtered unique index allows one current document of each type per account.
- A licence that does not pass the simulated rules (11 digits, a known category, not expired) is refused with 409 and
  nothing is saved. Verifying a document, with a status and a reason for refusing it, is another responsibility and is
  not part of this entity.
- Accounts sends the scan and the photo to Files through a client in `Clients/Files` (ADR 0015), confirms the file before
  the account points at it, and deletes it again if the account cannot be saved. When Files does not answer, an upload is
  refused with 503, a read answers without the URL, and deleting an account is refused so no file is left behind.

## Consequences

- A new kind of document needs no migration, but the database does not enforce what a parameter holds: the rules of each
  kind live in the entity, and a parameter is read as text.
- Looking for a document by one of its parameters (for instance, every licence that expires this month) is a query over a
  child table, not a column. If that becomes common, a column can be added for that parameter alone.
- The upload and the account are two stores. A file that the account stops pointing at (a replaced photo) is queued in the
  `FileDeletions` table in the same transaction, deleted right away, and retried by a job in the API until Files has
  deleted it, so a failed delete is never forgotten.
- A new file that cannot be saved is deleted at once, and nothing queues it, because the database is what failed. If that
  delete fails too, the confirmed file stays in Files until the owner's files are deleted by owner id. It needs two
  failures at the same time. The alternative (saving first and confirming afterwards) would need a way to undo the saved
  document.
