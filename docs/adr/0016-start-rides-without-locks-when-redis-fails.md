# 16. Start rides without locks when Redis fails

## Status

Accepted

## Context

ADR 0012 makes the database the guarantee of the single active ride rule and uses a Redis lock only to serialize
starts. That decision left open what a start does when Redis itself is down. Until now the lock call threw and the start
answered 500, so an outage of a component that gives no safety took the whole start flow down with it.

There was a second problem. With the default settings of StackExchange.Redis, a command sent while Redis is down waits
in a backlog for several seconds. The lock timeout of 500 ms expires first, `TryAcquireLockAsync` returns `null`, and the
start is refused with a 409 as if another start held the lock. The outage was then indistinguishable from contention.

The alternatives considered were:

- Fail closed: refuse every start with a 409 while Redis is down. The rule holds, but the availability of the start
  becomes that of Redis, which only exists to save work.
- Open a circuit breaker around the lock. It would avoid waiting on a dead store, but adds state and tuning for little
  gain, because a failing connection already answers at once.

## Decision

We will let a start go on without locks when the lock store fails.

- If acquiring a lock throws for any reason other than the cancellation of the caller, the start logs a warning and runs
  with a lease that holds no locks. A lock already taken is released first.
- The unique indexes in `rides-db` and the conditional reservation in Fleet keep the rule, so a race that the locks
  would have prevented ends in a 409 from the database, and the vehicle is released by the usual compensation.
- The Redis client of Rides uses `BacklogPolicy.FailFast`, so commands fail at once while Redis is down and the failure
  reaches the start instead of expiring as a lock timeout.

## Consequences

A Redis outage no longer stops rides from starting, and concurrent starts for one vehicle or account still produce exactly
one active ride. Concurrency tests with Redis stopped prove it.

Without locks every loser of a race pays for a call to Fleet and a failed insert, so load during an outage is higher.
Each degraded start writes a warning, which has to be alerted on, because the service keeps working without anyone
noticing. A Redis that is slow but connected still looks like contention and answers 409; only a failing connection
degrades.
