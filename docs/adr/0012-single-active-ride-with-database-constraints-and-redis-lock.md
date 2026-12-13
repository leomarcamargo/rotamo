# 12. Guarantee a single active ride with database constraints and serialize starts with a Redis lock

## Status

Accepted

## Context

The central rule of Rotamo is one active ride per vehicle and one per account. Two requests that start a ride for the
same vehicle or the same account at the same time must never both succeed, and the rule must hold even when a cache or a
lock service is unavailable.

A distributed lock alone cannot give that guarantee. A lock can expire while its holder is paused, the holder can lose
it after a network partition, and the Redis server can fail over before the lock is replicated. RedLock.net, the usual
answer to these gaps, has no way to tell the holder that the lock was lost, and its safety rests on timing assumptions
that a garbage collection pause or a slow call can break. Fencing tokens would fix it, but they need the protected
resource to check them, which here means the database anyway.

The alternatives considered were:

- A lock only, with RedLock.net or DistributedLock.Redis. Rejected: the rule would depend on the lock never failing.
- DistributedLock.SqlServer, which takes the lock in the service database with `sp_getapplock`. It removes Redis from the
  path, but every contended start then holds a database connection while it waits, and the lock shares the load and the
  failures of the database that it protects.
- Database constraints only. They are enough for correctness, but every loser of a race pays for a call to Fleet and a
  failed insert before it is refused.

## Decision

We will make the database the guarantee and use a Redis lock only to serialize starts.

- Filtered unique indexes in `rides-db` on the vehicle and on the account, over the active statuses, reject a second
  active ride whatever the lock does.
- A start takes `rides:lock:vehicle:{id}` and then `rides:lock:account:{id}` with DistributedLock.Redis. The order is
  always the same, so two starts can never wait for each other.
- Each lock is acquired with `TryAcquireLockAsync` and a short, configurable timeout. When a lock is not obtained the
  start is refused with a 409 ProblemDetails that explains the contention, before Fleet or the database are called. If
  the second lock is refused, the first is released.
- The operation observes the `HandleLostToken` of both locks. If either is lost midway, the operation is cancelled and
  the start is refused with a 409.

## Consequences

Concurrent starts for the same vehicle or account are refused early and cheaply, and the database still holds the rule if
the lock is lost, expires or is missing.

The lock gives no safety by itself, so no rule may be moved from the database to the lock. Each start does two lock
round trips to Redis before any other work, and a start that waits longer than the timeout is refused even though no
ride exists yet, so clients have to be ready to retry a 409. The timeout has to be watched against the real duration of
a start. Finish and cancel take no lock: they are protected by the `rowversion` of the ride.
