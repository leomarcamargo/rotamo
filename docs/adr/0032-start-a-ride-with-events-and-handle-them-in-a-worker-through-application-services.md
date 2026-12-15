# 32. Start a ride with events and handle them in a worker through Application services

## Status

Accepted (December 2026)

## Context

Until v0.3 the start of a ride was one synchronous chain: Rides reserved and confirmed the vehicle in Fleet over HTTP and
the ride was `InProgress` when the request answered. A vehicle that has to be unlocked through a telematics unit is slow
and can fail, and the answer cannot stay in the request. ADR 0022 says a consumer is a Worker, and ADR 0028 to 0031 give
the bus, the envelope, the retries and the outbox. What is missing is how the ride start uses them: who changes what, in
which order, and how the host of a worker calls the use case.

Two details of the code decided the shape.

- A Mediator handler is registered for every command of an Application assembly. A host that registers the Application
  must also satisfy every dependency of every handler: the Redis lock and the clients of Accounts and Fleet for Rides,
  the Files client for Fleet. A worker has none of them, and the dependency injection validation of the development host
  rejects it.
- A message can be repeated or arrive after a newer one, and the consumer has to produce one effect.

## Decision

We will start a ride in four steps, each one a change of state saved together with its event through the outbox.

1. `POST /rides` reserves the vehicle in Fleet (synchronous, as before: the database guarantee and the lock stay), stores
   the ride as `Pending` with `RideRequested` in the outbox, and answers `202 Accepted`.
2. Fleet.Worker consumes `RideRequested` from `fleet.rides-events`, unlocks the vehicle through the telematics (simulated
   until v0.5), confirms the reservation and the vehicle goes `InRide`, and saves `VehicleUnlocked`. If it cannot, it saves
   `VehicleUnlockFailed` and leaves the reservation to be released by step 4.
3. Rides.Worker consumes `VehicleUnlocked` from `rides.fleet-events` and the ride becomes `InProgress` with `RideStarted`,
   or consumes `VehicleUnlockFailed` and the ride becomes `Failed` with `RideFailed`. A job in the same worker fails a
   ride that stays `Pending` for more than `PendingRides:Timeout` (2 minutes by default, shorter than the reservation of
   Fleet) and saves `RideFailed` too.
4. Fleet.Worker consumes `RideFailed`, `RideCancelled` and `RideFinished`, locks the vehicle and makes it `Available`.
   This replaces the synchronous release that Rides did at the end of a ride. The release over HTTP stays only as the
   compensation of a start that fails after the reservation.

The host of a worker calls an **Application service**, not a command: `IPendingRideService` in Rides and
`IRideVehicleService` in Fleet, registered by `AddRidesEventHandling` and `AddFleetEventHandling`, which only the worker
calls. The service owns the transaction: it registers the message in the inbox, changes the aggregate, enqueues the event
and saves once. The message handler of the worker only reads the envelope, deserializes the payload and calls the service;
a payload that does not deserialize is a permanent error and goes to the dead-letter table (ADR 0030).

Order and repetition:

- Each aggregate carries a `Version` that grows with each change, and every event carries it in the envelope (ADR 0029).
  Fleet keeps the last version of the ride it applied to the reservation (`Reservation.RideVersion`) and drops a message
  that is not newer, so `RideFailed` arriving before `RideRequested` leaves the vehicle free.
- Rides only moves a ride that is `Pending`, so a `VehicleUnlocked` that arrives after the timeout is ignored. Fleet then
  locks the vehicle when it consumes the `RideFailed` that ended the ride.
- `rides.fleet-events` has a single active consumer and each consumer handles one message at a time.
- The inbox record is saved in the same unit of work as the effect, so a repeated message changes nothing.

## Consequences

- A ride is `Pending` for a moment: the account reads it to see `InProgress` or `Failed`. A client that expected `201` and
  an `InProgress` ride has to change.
- Finishing a ride frees the vehicle in Rides at once, but Fleet frees it when the worker consumes `RideFinished`. A rider who
  starts another ride on the same vehicle in that short window gets a 409 from the reservation, and the vehicle stays
  `InRide` for as long as Fleet.Worker is down. This is accepted as eventual consistency.
- `PendingRides:Timeout` (Rides) has to stay below `Reservations:Duration` (Fleet). The settings live in two services, so
  nothing checks the pair: a timeout above the reservation lets Fleet expire it before the ride fails.
- The vehicle is `Reserved` between the request and the unlock. If nothing answers, the ride fails by timeout and Fleet
  releases it, and the reservation sweep of Fleet remains as the last safety net.
- The worker hosts have no Mediator, no pipeline and no validators. A new event handler is a method of the service, tested
  against a real database like the others.
- Every service that consumes events gets a worker project, an image, an AppHost resource, a Compose entry and a CI step.
- Two hosts publish the outbox of a service (the API and the worker); `READPAST` keeps them from taking the same rows.
