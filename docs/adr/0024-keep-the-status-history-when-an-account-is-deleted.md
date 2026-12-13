# 24. Keep the status history when an account is deleted

## Status

Accepted (December 2026)

## Context

`AccountStatusChange` is only ever added, never changed or removed, and it is the record of why an account was blocked.
It had a foreign key to the account that cascaded the delete, so deleting an account erased its history. An operator
blocks an account and later unblocks it; the person then deletes the account (allowed, because it is active) and signs up
again with the same login. The back office could no longer show that the person had been blocked.

A blocked account already cannot be deleted, for the same reason.

## Decision

We will keep the status history when the account is deleted, by removing the foreign key from `AccountStatusChanges` to
`Accounts`. The column `AccountId` stays, with its index, so the history of a login is still found by it.

The other data of the account (payment methods, documents and files) goes with the account, as the person asked.

## Consequences

- The history outlives the account, so the person's identifier stays in it after the deletion. It holds no name, e-mail or
  document, only the identifier, the action, the reason and the operator.
- The database no longer refuses an entry for an account that does not exist. The only writer is `Account.Block` and
  `Account.Unblock`, which return the entry for an account that was just loaded.
- Reading the history of a deleted account answers 404, because the route checks that the account exists. A back office
  that needs to see it later will need a route for it.
