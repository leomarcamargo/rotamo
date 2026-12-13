# 19. Check the account status synchronously before a ride starts

## Status

Accepted

## Context

An operator can block an account, and a blocked account must not start rides. The Accounts service owns the status, and
Rides has to learn it. Three ways were considered:

- A claim in the token, filled from a Keycloak attribute. The check is free for Rides, but a block only reaches the
  accounts that sign in again, so a blocked account keeps starting rides until its token expires. Accounts would also
  have to write to the Keycloak Admin API, which gives it a second identity system to keep in step with its own database.
- A projection in Rides, fed by an event of Accounts. It needs no call at start, but it needs the messaging that arrives
  in the next release, and it is eventually consistent: there is a window in which a blocked account still starts.
- A synchronous query of Accounts at the start of every ride. It costs a call, but the answer is the current status.

The call also needs a policy for the cases where there is no answer. An unknown account is not a blocked one, and an
outage of Accounts is not an answer.

## Decision

We will make Rides ask Accounts for the status of the account before it starts a ride.

- Rides calls `GET /api/v1/accounts/{id}/status` with the token of its own client, asking for the audience
  `rotamo-accounts-api` and the new scope `accounts.status.read` (ADR 0017). Only `rotamo-rides` is granted the scope,
  and Accounts also checks the `azp` claim.
- The check comes first in the start, before any lock is taken, so a blocked account never holds a lock or a vehicle.
- A blocked account is refused with a 403 (`ForbiddenException`). The check fails closed: if Accounts does not answer, the
  start is refused with a 503 (`DependencyUnavailableException`) instead of letting a blocked account through. This is
  the opposite of ADR 0016 on purpose: the Redis lock only saves work, while the block is a rule of the business.
- An account that Accounts does not know is not blocked: the route answers 200 with `exists: false`. A profile is
  created on the first call to `GET /api/v1/me`, and this release does not require one to start a ride. A 404 from the
  route is not an unknown account but a wrong address, so it is treated as no answer (503).
- A blocked account cannot be deleted. Deleting it and opening the profile again would create a new account without the
  block.
- Blocking does not cancel a ride that is already in progress; it only stops the next start.

## Consequences

A block takes effect at once, with no expiry window and no new infrastructure. Every start pays for one HTTP call, and
Accounts becomes a dependency of starting a ride: its availability bounds the availability of the start, which the 503
makes visible.

When the messaging of the next release is in place, a projection can answer the question locally and keep this call as
the fallback for an account that is not in it yet. That change is a new record, not an edit of this one.
