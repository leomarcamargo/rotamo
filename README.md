# Rotamo

Vehicle sharing platform built as .NET microservices in a monorepo, orchestrated with Aspire.

The business is deliberately simple. The point of the project is what surrounds it: service boundaries, integrations,
reliability and a way of working that a team could follow. Every external provider is simulated.

Rotamo is the evolution of Urbanify, a two-API vehicle rental system.

## Current state

Four services run today, each with its own database, and they talk only through HTTP APIs:

- **Accounts**: the profile of each person, payment methods, documents (the driver licence first), the reference to the profile photo, and the block of an account with its history. It keeps no file: photos and scans are in Files.
- **Files**: the files of other services, internal only: the format comes from the first bytes, each folder has its own
  policy, read URLs are signed and short, and an upload nobody confirms is removed. Accounts keeps the profile photo and the scans of the documents there.
- **Fleet**: vehicles and their idempotent reservations.
- **Rides**: the ride lifecycle. Starting a ride checks the account status in Accounts, takes a Redis lock, reserves the
  vehicle in Fleet and stores the ride, compensating when a step fails.

The database holds the rule of one active ride per vehicle and per account with filtered unique indexes; the Redis lock
only serializes the starts. Every API validates the JWT tokens of Keycloak with the shared security library, and the
account is the `sub` claim of the token. Messaging, telemetry, billing, payments, notifications, the API gateway and the
backoffice are tracked in the [roadmap](https://github.com/users/leomarcamargo/projects/1).

```mermaid
flowchart LR
    client([Client]) --> rides[Rides API]
    client --> fleet[Fleet API]
    client --> accounts[Accounts API]
    accounts -- photo and document scans --> files[Files API]
    rides -- reserve and release vehicle --> fleet
    rides -- account status before a start --> accounts
    rides -- locks per vehicle and account --> redis[(Redis)]
    rides --> ridesdb[(rides-db)]
    fleet --> fleetdb[(fleet-db)]
    accounts --> accountsdb[(accounts-db)]
    files --> filesdb[(files-db)]
    setup[Rotamo.Setup] -. databases, logins, migrations .-> ridesdb
    setup -.-> fleetdb
    setup -.-> accountsdb
    setup -.-> filesdb
```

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

To try it, send the "Create a vehicle" request of
[Rotamo.Fleet.API.http](src/Services/Fleet/Rotamo.Fleet.API/Rotamo.Fleet.API.http) from Visual Studio, Rider or VS
Code with the REST Client extension, then list the vehicles:

```shell
curl http://localhost:5102/api/v1/vehicles
```

Each API has an `.http` file with its requests. Ports, profiles, Docker Compose and demo users are in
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
- [Accounts](src/Services/Accounts/README.md), [Files](src/Services/Files/README.md), [Fleet](src/Services/Fleet/README.md) and
  [Rides](src/Services/Rides/README.md)
- [Contributing](CONTRIBUTING.md)
- [Third-party licenses](docs/licenses.md)

## License

[MIT](LICENSE)
