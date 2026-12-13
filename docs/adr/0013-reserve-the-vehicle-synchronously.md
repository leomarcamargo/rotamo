# 13. Reserve the vehicle synchronously and keep the rest of the flow asynchronous

## Status

Accepted

## Context

Starting a ride needs a vehicle that no other ride holds, and the vehicle belongs to Fleet while the ride belongs to
Rides. Each service has its own database, so one transaction cannot cover both. If Rides stored the ride first and told
Fleet afterwards, two accounts could be promised the same vehicle until the message arrived. If everything were
synchronous, a slow Fleet or a slow downstream service would hold the account's request.

The one rule that must never break is that a vehicle is not shared. Billing, notifications and telemetry can follow later
without that risk.

The alternatives considered were:

- Fully asynchronous start through events. Rejected: the account would get an answer before the vehicle was secured, and
  the single-vehicle rule would depend on message timing.
- A distributed transaction or two-phase commit between the two databases. Rejected: it couples the services and no
  component of the stack supports it.
- A synchronous reservation in Fleet, with compensation in Rides. Chosen.

## Decision

We will reserve the vehicle in Fleet with a synchronous HTTP call and keep everything after the ride starts
asynchronous.

- Rides calls `POST /api/v1/vehicles/{id}/reservations` with the ride id as `Idempotency-Key`, then confirms the
  reservation, and only then stores the ride. The call is never retried automatically, because a repeat is the caller's
  decision; repeating it with the same key is safe.
- If the reservation is refused or storing the ride fails, Rides releases the vehicle. Before releasing after a failure
  that may have come after the commit (a cancellation or a timeout), Rides asks the database whether the ride was
  stored: a stored ride keeps its vehicle and the start succeeds. If the database cannot answer, the vehicle is not
  released, because sharing a vehicle is worse than a vehicle that stays held for a while.
- The release does not observe the token of the request, has its own short timeout per attempt, is repeated up to three
  times and never throws: a release that still fails is logged.
- An unconfirmed reservation expires, and a Fleet job releases the expired ones, so a crashed or partitioned Rides does
  not hold a vehicle for ever.
- Finish and cancel release the vehicle after the ride is saved. The ride is the source of truth: a failed release does
  not undo it.

## Consequences

The vehicle cannot be promised twice, and the account gets an answer that already reflects it. A start depends on Fleet
being up, and so does finishing a ride, which reads the telemetry and releases the vehicle. During a Fleet outage new
rides are refused and rides in progress cannot be finished, but they can be cancelled in Rides, and the vehicle is
released when Fleet is back only if the release is retried.

A confirmed reservation has no expiry. A release that fails on every attempt, or a crash between the confirmation and
the storing of the ride, leaves the vehicle in a ride in Fleet until it is released again. The retries cover a brief
outage only. The rest is closed by the release that moves to the outbox and the events of the Reliable Messaging
release, where Fleet releases the vehicle when it receives the end of the ride. Until then, the warning log of the failed
release shows when it happened.

Compensation is best effort and the database of Rides remains the guarantee of the single active ride
([ADR 0012](0012-single-active-ride-with-database-constraints-and-redis-lock.md)).
