---
paths:
  - "src/Services/Rides/**"
  - "**/*CrossCutting.Redis/**"
---

# Concurrency

The rule is "one active ride per vehicle and one per account". The database holds it; Redis only serializes.

## Layers of protection

1. **Database (the guarantee).** Filtered unique indexes on the active statuses, plus `rowversion`. A violation of
   the index is translated to a `BusinessException` (409). It works with Redis up, down or slow.
2. **Redis lock (serialization).** `RideStartLock` takes the vehicle lock and then the account lock, always in that
   order, so two starts never wait for each other. It reduces contention and failed inserts; it is never the only
   protection (ADR 0012).
3. **Fleet reservation.** The vehicle is reserved synchronously in Fleet with `Idempotency-Key = rideId` and no
   automatic retry (ADR 0013). It is confirmed, and later released, by Fleet.Worker when it consumes the events of the
   ride (ADR 0032).

## Rules

- Never replace or relax a database constraint because a lock exists.
- Lock names come from `RideStartLock.VehicleLockName` and `AccountLockName`. Do not build a name elsewhere.
- Take locks in the fixed order. A new lock extends the order; document it in the type that takes them.
- A lock is held through a lease that is always disposed, and the release never throws (`ILockReleaseService`).
- A lock that is not acquired in `AcquireTimeout` is contention: answer 409, do not wait longer.
- When the lock store fails (Redis down), log a warning and go on without locks (ADR 0016). Only a failing connection
  degrades; a slow Redis still answers 409. The Redis client uses `BacklogPolicy.FailFast`.
- Compensation: if anything fails after the reservation, release the vehicle, unless the database shows that the ride
  was stored. A start that fails after a possible commit keeps its vehicle. The release is repeated up to three times
  and a failure is logged, never thrown over the saved ride.
- Calls to another service are not retried automatically when they change state; a repeat uses the same
  `Idempotency-Key`.

## Tests

Every change here needs the concurrency tests, with and without Redis (see `testing.md`): the same number of
simultaneous starts, exactly one active ride, 409 for the rest and the vehicles of the refused starts back to
`Available`.
