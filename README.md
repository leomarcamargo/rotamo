# Rotamo

Vehicle sharing platform built as .NET microservices in a monorepo, orchestrated with Aspire.

The business is deliberately simple. The point of the project is what surrounds it: service boundaries, integrations,
reliability and a way of working that a team could follow. Every external provider is simulated.

Rotamo is the evolution of Urbanify, a two-API vehicle rental system.

## Current state

The latest release, `v0.2 · Single Active Ride`, builds on the platform of `v0.1 · Foundation` (the local
infrastructure, CI and the project conventions) and delivers the core business rule: **one active ride per vehicle and
one per account**. The database holds the rule with filtered unique indexes, and a Redis lock only serializes the starts.
Fleet reserves vehicles with idempotent reservations that expire, and a ride start reserves the vehicle, stores the ride
and compensates when something fails. Rides and Fleet validate JWT tokens from Keycloak with the shared security library, and Rides calls Fleet with its own
token. Messaging, telemetry, billing, payments,
notifications, the API gateway and the backoffice come in the next releases, tracked in the
[roadmap](https://github.com/users/leomarcamargo/projects/1). The account is the `sub` claim of the token.

```mermaid
flowchart LR
    client([Client]) --> rides[Rides API]
    client --> fleet[Fleet API]
    rides -- reserve and release vehicle --> fleet
    rides -- locks per vehicle and account --> redis[(Redis)]
    rides --> ridesdb[(rides-db)]
    fleet --> fleetdb[(fleet-db)]
    setup[Rotamo.Setup] -. databases, logins, migrations .-> ridesdb
    setup -.-> fleetdb
```

Keycloak, OpenBao, RabbitMQ, Azurite and Mailpit already start with the platform, ready for the releases that use them.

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
- [Accounts](src/Services/Accounts/README.md), [Fleet](src/Services/Fleet/README.md) and [Rides](src/Services/Rides/README.md)
- [Contributing](CONTRIBUTING.md)
- [Third-party licenses](docs/licenses.md)

## License

[MIT](LICENSE)
