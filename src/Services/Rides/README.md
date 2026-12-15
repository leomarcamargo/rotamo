# Rides

Owns the life cycle of a ride: start, finish and cancel.

A `Ride` is a state machine: `Pending`, `InProgress`, `Finished`, `Cancelled` and `Failed`. Only `Pending` and
`InProgress` rides are active. The database guarantees the single-active-ride rule: filtered unique indexes on
`VehicleId` and on `AccountId` (`WHERE Status IN ('Pending', 'InProgress')`) reject a second active ride, and a
`rowversion` rejects two requests that change the same ride. Both become a 409.

## Projects

| Project | Content |
|---|---|
| `Rotamo.Rides.Domain` | Entities, enums and the repository contract |
| `Rotamo.Rides.Application` | CQRS with Mediator: `Commands` and `Queries`, with FluentValidation validators, the services that release vehicles and locks, and `Clients/Fleet` and `Clients/Accounts`, the interfaces and the HTTP clients of the Fleet and Accounts APIs |
| `Rotamo.Rides.Infrastructure.Data` | EF Core context, mappings, repository and migrations |
| `Rotamo.Rides.API` | HTTP endpoints, on port 5103, and the composition in `Program.cs` |
| `Rotamo.Rides.UnitTests` | State machine, handler, lock and service tests with in-memory fakes; no Docker needed |
| `Rotamo.Rides.IntegrationTests` | Database constraint, endpoint and concurrency tests (parallel starts, with and without Redis) against SQL Server and Redis containers, with a fake Fleet and a fake Accounts |
| `Rotamo.Rides.TestSupport` | The lock fakes shared by both test projects |

## Endpoints

| Method | Route | Errors |
|---|---|---|
| `GET` | `/api/v1/rides?status=&page=&pageSize=` | 400 (invalid status or page) |
| `GET` | `/api/v1/rides/{id}` | 404 (also a ride of another account) |
| `GET` | `/api/v1/rides/vehicle/{vehicleId}` | — |
| `POST` | `/api/v1/rides` | 400 (no vehicle id), 403 (the account is blocked), 404 (unknown vehicle), 409 (vehicle not available, vehicle or account with an active ride, or a start for the same vehicle or account in progress), 503 (Accounts did not answer) |
| `PATCH` | `/api/v1/rides/{id}/finish` | 404 (also a ride of another account), 409 (ride not in progress, or changed at the same time) |
| `PATCH` | `/api/v1/rides/{id}/cancel` | 404 (also a ride of another account), 409 (ride not active, or changed at the same time) |

Every route needs the access token of a user with the role `account` and the audience `rotamo-rides-api`: 401 without a
valid token, 403 for another role. The account is the `sub` claim. Rides calls Fleet with the token of its own client
(`rotamo-rides`), asking in each call only for the audience and the scope that call needs (`fleet.reservations.write` to
reserve, confirm and release, `fleet.telemetry.read` to read telemetry). The client secret comes from OpenBao.

The list returns the rides of the account in the token (`sub`), the most recent first, 20 per page by default and 100 at most.

Errors are returned as ProblemDetails; a 400 from validation lists the errors by field.

## Dependencies

- **Fleet** (HTTP): a start reserves the vehicle (`POST .../reservations`, with the ride id as `Idempotency-Key`, never retried
  automatically) and stores the ride as `Pending`. Fleet confirms the reservation when it unlocks the vehicle (see
  [Events](#events)). If anything fails after the reservation, the vehicle is released
  (`DELETE .../reservations/{rideId}`, up to three attempts), unless the database shows that the ride was stored.
  Finish also reads the latest telemetry. Finish and cancel no longer call Fleet to release the vehicle: Fleet does it
  when it consumes the event.
- **RabbitMQ**: the events of a ride are saved with it in the outbox of `rides-db` and published in the background
  ([ADR 0031](../../../docs/adr/0031-publish-through-a-transactional-outbox-and-consume-through-an-inbox-without-a-messaging-framework.md)).
- **Accounts** (HTTP): before a start takes any lock, Rides asks `GET /api/v1/accounts/{id}/status` (audience
  `rotamo-accounts-api`, scope `accounts.status.read`). A blocked account is refused with 403 and a start whose answer
  cannot be had is refused with 503. An account that Accounts says it does not know is not blocked, and any other answer, a 404 included, refuses the start
  ([ADR 0019](../../../docs/adr/0019-check-the-account-status-synchronously-before-a-ride-starts.md)).
- **Redis**: a start takes `rides:lock:vehicle:{id}` and then `rides:lock:account:{id}`, always in that order, with a short
  timeout (`RideLocks:AcquireTimeout`, 500 ms by default). A start that cannot get a lock answers 409, and a start that
  loses a lock midway is cancelled with 409. The locks only serialize: the database holds the rule when a lock is
  missing ([ADR 0012](../../../docs/adr/0012-single-active-ride-with-database-constraints-and-redis-lock.md)).
  When Redis itself fails, the start goes on without locks and logs a warning, and the database alone keeps the rule
  ([ADR 0016](../../../docs/adr/0016-start-rides-without-locks-when-redis-fails.md)).

## Events

`POST /api/v1/rides` answers `202 Accepted` with the ride `Pending` and saves `RideRequested` with it. The rest happens
in `Rotamo.Rides.Worker`
([ADR 0032](../../../docs/adr/0032-start-a-ride-with-events-and-handle-them-in-a-worker-through-application-services.md)):

| Event | Published when |
|---|---|
| `RideRequested` | the ride is stored `Pending` |
| `RideStarted` | the worker consumed `VehicleUnlocked` and the ride is `InProgress` |
| `RideFailed` | the worker consumed `VehicleUnlockFailed`, or the ride stayed `Pending` longer than `PendingRides:Timeout` |
| `RideFinished`, `RideCancelled` | the ride is finished or cancelled; Fleet locks and releases the vehicle |

The worker consumes `rides.fleet-events` (a single active consumer) and ignores a message for a ride that is no longer
`Pending`, and the Fleet events it does not use (such as `VehicleStatusChanged`). Fleet frees the vehicle of a finished or
cancelled ride when it consumes the event, so starting another ride on the same vehicle right away can answer 409 until
then.

| Setting | Default | Meaning |
|---|---|---|
| `PendingRides:Timeout` | `00:02:00` | How long a ride may wait for its vehicle; keep it below `Reservations:Duration` of Fleet |
| `PendingRides:SweepInterval` | `00:00:30` | How often the worker looks for stale pending rides |

## Database

`rides-db`, accessed with the `rides` login. `Rotamo.Setup` applies the migrations; the API never does. To add one:

```shell
dotnet ef migrations add <Name> --project src/Services/Rides/Rotamo.Rides.Infrastructure.Data --startup-project src/Services/Rides/Rotamo.Rides.Infrastructure.Data --output-dir Migrations
```

## Run

Docker must be running. The `rides` profile starts Rides and its worker, Fleet and its worker, and Accounts (which it calls), and the infrastructure they need:

```shell
aspire run -- --profile rides
```

In Visual Studio, open `Rotamo.Rides.slnx` and choose the `rides` startup profile. Details in
[local development](../../../docs/runbook/local-dev.md#run-profiles).

## Tests

Docker must be running.

```shell
dotnet test --solution src/Services/Rides/Rotamo.Rides.slnx
```
