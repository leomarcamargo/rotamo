# Rotamo

Vehicle sharing platform built as .NET microservices in a monorepo, orchestrated with Aspire.

The business is deliberately simple. The point of the project is what surrounds it: service boundaries, integrations,
reliability and a way of working that a team could follow. Every external provider is simulated.

Rotamo is the evolution of Urbanify, a two-API vehicle rental system.

## Current state

Four services, a gateway and a back office run today. Each service has its own database, and they talk only through HTTP APIs:

- **Accounts**: the profile of each person, payment methods, documents (the driver licence first), the reference to the profile photo, and the block of an account with its history. It keeps no file: photos and scans are in Files.
- **Files**: the files of other services, internal only: the format comes from the first bytes, each folder has its own
  policy, read URLs are signed and short, and an upload nobody confirms is removed. Accounts keeps the profile photo and the scans of the documents there.
- **Fleet**: vehicles, their photo (kept in Files) and their idempotent reservations.
- **Rides**: the ride lifecycle. Starting a ride checks the account status in Accounts, takes a Redis lock, reserves the
  vehicle in Fleet and stores the ride as pending with `RideRequested` in an outbox, compensating when a step fails.
  `Rides.Worker` and `Fleet.Worker` then unlock the vehicle through events, and the ride starts or fails (ADR 0032).
- **Gateway**: the only entry point for clients, on port 5000 (YARP). It publishes only the public routes of Accounts,
  Fleet and Rides, rejects calls without a valid token, limits the rate per user and per address and the size of a body,
  adds CORS and a correlation id, and serves the API reference (Scalar) at `/scalar` with the sign-in of Keycloak.
- **Back office**: the screen of the operators, on port 5100 (Blazor, interactive server rendering, no UI framework). It signs the
  operator in with Keycloak, keeps the tokens on the server and calls Fleet and Accounts directly with the token of the
  operator: vehicles (list, register, edit, maintenance, photo) and accounts (profile and photo, documents, status history,
  block and unblock). See [the README](src/Web/README.md).

The database holds the rule of one active ride per vehicle and per account with filtered unique indexes; the Redis lock
only serializes the starts. Every API validates the JWT tokens of Keycloak with the shared security library, and the
account is the `sub` claim of the token. Messaging, telemetry, billing, payments and notifications
are tracked in the [roadmap](https://github.com/users/leomarcamargo/projects/1).

![Architecture](./docs/architecture/architecture.png)

The diagram is a [draw.io file](./docs/architecture/architecture.drawio); see [docs/architecture](./docs/architecture/README.md).

The platform also starts Keycloak (identity), OpenBao (secrets) and Azurite (the blobs behind Files), which the services use, and
RabbitMQ and Mailpit, which wait for the messaging and notifications still to come.

## Quick start

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download), Docker running and Git. The commands work in any
shell, on Windows, Linux or macOS.

```shell
git clone https://github.com/leomarcamargo/rotamo.git
```

```shell
cd rotamo
```

```shell
dotnet run --project src/Platform/Rotamo.AppHost
```

The first start takes a few minutes. No configuration is needed. Open the dashboard link printed in the console and
wait for the services to become healthy.

To try it, open the back office at <http://localhost:5100> and sign in as `operator@demo` (the password is in the
[runbook](docs/runbook/local-dev.md#keycloak-realm-rotamo)). Register a vehicle, then see it in the list. The API
reference, with its own sign-in, is at <http://localhost:5000/scalar>.

Every API needs a token from Keycloak, so a request without one answers 401. Each API has an `.http` file with its
requests and the way to get a token. Ports, profiles, Docker Compose and demo users are in
[local development](docs/runbook/local-dev.md).

## Stack

.NET 11, ASP.NET Core Minimal APIs, EF Core with SQL Server, Aspire 17, Redis, RabbitMQ, Mediator (CQRS),
FluentValidation, xUnit v3, Shouldly and Testcontainers.

## Repository layout

| Folder | Content |
|---|---|
| `src/Platform/` | AppHost, service defaults and the one-shot Setup |
| `src/BuildingBlocks/` | Shared technical libraries, with no business rules |
| `src/Services/` | One folder per service, with its own solution, projects and README |
| `tests/` | Test projects, grouped as in `src/` |
| `infra/` | Keycloak and OpenBao images |
| `deploy/compose/` | Docker Compose file generated from the AppHost, and its smoke test |
| `docs/` | Runbook, architecture decisions and licenses |

## Documentation

- [Local development](docs/runbook/local-dev.md)
- [Architecture decisions](docs/adr/README.md)
- [Accounts](src/Services/Accounts/README.md), [Files](src/Services/Files/README.md), [Fleet](src/Services/Fleet/README.md),
  [Rides](src/Services/Rides/README.md) and the [Gateway](src/Gateway/README.md)
- [Contributing](CONTRIBUTING.md)
- [Third-party licenses](docs/licenses.md)

## License

[MIT](LICENSE)
