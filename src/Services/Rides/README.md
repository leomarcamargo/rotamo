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
  automatically) and confirms the reservation before the ride is stored. If anything fails after the reservation, the
  vehicle is released (`DELETE .../reservations/{rideId}`, up to three attempts), unless the database shows that the ride
  was stored. Finish and cancel release the vehicle after the ride is saved; a failed release is logged and does not
  undo the ride, but a confirmed reservation does not expire, so that vehicle stays in a ride in Fleet until it is
  released again.
  Finish also reads the latest telemetry.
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

## Database

`rides-db`, accessed with the `rides` login. `Rotamo.Setup` applies the migrations; the API never does. To add one:

```shell
dotnet ef migrations add <Name> --project src/Services/Rides/Rotamo.Rides.Infrastructure.Data --startup-project src/Services/Rides/Rotamo.Rides.Infrastructure.Data --output-dir Migrations
```

## Run

Docker must be running. The `rides` profile starts Rides, Fleet and Accounts (which it calls) and the infrastructure they need:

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
