# Fleet

Owns the vehicles, their status and their reservations. Formerly the Vehicles API.

## Projects

| Project | Content |
|---|---|
| `Rotamo.Fleet.Domain` | Entities (`Vehicle`, `Reservation`), enums and the repository contracts (`IVehicleRepository`, `IReservationRepository`) |
| `Rotamo.Fleet.Application` | CQRS with Mediator: `Commands` and `Queries`, with FluentValidation validators |
| `Rotamo.Fleet.Infrastructure.Data` | EF Core context, mappings, repository and migrations |
| `Rotamo.Fleet.API` | HTTP endpoints, on port 5102, and the job that releases expired reservations |
| `Rotamo.Fleet.UnitTests` | Unit tests of the vehicle and the reservation; no Docker needed |
| `Rotamo.Fleet.IntegrationTests` | Endpoint tests against a SQL Server container |

## Vehicle states

A vehicle is created `Available`. Its status changes only through the methods of `Vehicle`; any other combination is
refused with a `BusinessException` (409).

| Method | From | To |
|---|---|---|
| `Reserve` | `Available` | `Reserved` |
| `ConfirmRide` | `Reserved` | `InRide` |
| `Release` | `Reserved`, `InRide` | `Available` |
| `PutInMaintenance` | `Available`, `Unavailable` | `Maintenance` |
| `MarkUnavailable` | `Available` | `Unavailable` |
| `Activate` | `Maintenance`, `Unavailable` | `Available` |

`ConfirmRide` and `Release` also require the ride that holds the vehicle, and `ConfirmRide` refuses a reservation past
its deadline. No endpoint calls `MarkUnavailable` yet.

## Reservations

A ride reserves a vehicle with its own identifier in the `Idempotency-Key` header. Since v0.4 the reservation is confirmed
and the vehicle released by `Rotamo.Fleet.Worker`, not by Rides (see [Events](#events)); the HTTP routes to confirm and
release remain, and Rides still releases over HTTP to compensate a start that failed after the reservation.

- **One winner.** The vehicle has a `rowversion`: of concurrent requests for it, only the first save succeeds and the
  others get 409.
- **One reservation per ride.** The ride is the key of the `Reservations` table. Repeating the request returns the same
  response; after the reservation is released or expires, or on another vehicle, the key gets 409.
- **Expiry.** A reservation that is not confirmed expires. A job in the API releases the vehicle, which stays
  `Reserved` until the job runs, but a new reservation does not wait for it: it takes over a vehicle whose
  reservation is past its deadline. Each run releases up to 100 vehicles, the oldest first.

| Setting | Default | Meaning |
|---|---|---|
| `Reservations:Duration` | `00:05:00` | How long a ride has to confirm; keep it above `PendingRides:Timeout` of Rides |
| `Reservations:SweepInterval` | `00:00:30` | How often the job runs |

Both accept from 1 second to 1 day; the API does not start with a value outside that range.

## Events

`Rotamo.Fleet.Worker` consumes `fleet.rides-events` and keeps the vehicle in step with the ride
([ADR 0032](../../../docs/adr/0032-start-a-ride-with-events-and-handle-them-in-a-worker-through-application-services.md)):

| Consumes | Does | Publishes |
|---|---|---|
| `RideRequested` | unlocks the vehicle through the telematics, confirms the reservation, vehicle `InRide` | `VehicleUnlocked`, or `VehicleUnlockFailed` when it cannot |
| `RideFailed`, `RideCancelled`, `RideFinished` | locks the vehicle and makes it `Available` | |

A message is applied once (inbox) and only if its ride version is newer than the last one applied to the reservation
(`Reservation.RideVersion`), so a late or repeated message changes nothing. The telematics is simulated: every command
succeeds, except the unlock of a plate listed in `FakeTelematics:UnlockFailurePlates`, which exercises the failure path.
Each aggregate carries a `Version` that goes in the envelope of its events.

## Endpoints

All routes start with `/api/v1`. None requires authentication yet.

| Method | Route | Errors |
|---|---|---|
| `GET` | `/vehicles?status=&category=&energyType=&page=&pageSize=` | 400 |
| `GET` | `/vehicles/{id}` | 404 |
| `GET` | `/vehicles/{id}/status` | 404 |
| `GET` | `/vehicles/{id}/telemetry/latest` | 404 |
| `POST` | `/vehicles` | 400, 409 (plate already registered) |
| `PUT` | `/vehicles/{id}` | 400, 404, 409 (plate already registered or concurrent change) |
| `POST` | `/vehicles/{id}/maintenance` | 404, 409 (neither available nor unavailable) |
| `DELETE` | `/vehicles/{id}/maintenance` | 404, 409 (neither in maintenance nor unavailable) |
| `PUT` | `/vehicles/{id}/photo` (multipart, field `photo`) | 400 (empty, too large or not an accepted image), 404, 413, 503 (Files does not answer) |
| `DELETE` | `/vehicles/{id}/photo` | 404 |
| `POST` | `/vehicles/{id}/reservations` | 400 (no `Idempotency-Key`), 404, 409 (vehicle not available, or the key no longer holds it) |
| `PUT` | `/vehicles/{id}/reservations/{rideId}/confirmation` | 404 (no such reservation), 409 (released or expired) |
| `DELETE` | `/vehicles/{id}/reservations/{rideId}` | 404 (vehicle), 409 (concurrent changes) |

Confirming and releasing answer 204, also when repeated; releasing what the ride does not hold changes nothing.

The list is ordered by plate and returns `items`, `page`, `pageSize` (default 20, at most 100) and `totalCount`.
Telemetry is provisional: every vehicle reports 1000 km and 80% energy.

The photo is a file in the folder `vehicle-images` of the [Files](../Files/README.md) service (JPEG, PNG or WebP, up to 2 MB, format checked from the bytes). It is confirmed in Files before the vehicle points at it, and the previous one is deleted after the save (a failure to delete is logged). Reading a vehicle returns `photoUrl`, a signed URL that lasts five minutes, and answers without it when Files does not answer. The creation, edit and maintenance routes do not fill `photoUrl`. The photo routes are not published by the gateway: the back office calls them directly.

Creating and editing take a plate of up to 15 characters, a model of up to 100, a category (`Economy`, `Comfort` or
`Premium`) and an energy type (`Electric` or `Combustion`).

## Authentication

Every route needs a token issued for the audience `rotamo-fleet-api` (401 otherwise):

| Routes | Who may call | 403 when |
|---|---|---|
| Vehicles (list, read, status, create, edit, maintenance, photo) | a user with the role `fleet-operator` or `admin` | the user has another role |
| `/vehicles/{id}/reservations/**` | the client `rotamo-rides` with the scope `fleet.reservations.write` | the scope or the client is missing |
| `/vehicles/{id}/telemetry/latest` | a service with the scope `fleet.telemetry.read` | the scope is missing |

Errors are returned as ProblemDetails; a 400 from validation lists the errors by field.

## Database

`fleet-db`, accessed with the `fleet` login. A local database that holds vehicles from before the
`AddVehicleStateMachine` migration has to be
[recreated](../../../docs/runbook/local-dev.md#recreate-one-database). `Rotamo.Setup` applies the migrations; the API
never does. To add one:

```shell
dotnet ef migrations add <Name> --project src/Services/Fleet/Rotamo.Fleet.Infrastructure.Data --startup-project src/Services/Fleet/Rotamo.Fleet.Infrastructure.Data --output-dir Migrations
```

## Run

Docker must be running. The `fleet` profile starts only Fleet and the infrastructure it needs:

```shell
aspire run -- --profile fleet
```

In Visual Studio, open `Rotamo.Fleet.slnx` and choose the `fleet` startup profile. Details in
[local development](../../../docs/runbook/local-dev.md#run-profiles).

## Tests

Docker must be running.

```shell
dotnet test --solution src/Services/Fleet/Rotamo.Fleet.slnx
```
