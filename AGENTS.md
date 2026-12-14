# Rotamo

Vehicle sharing built as .NET microservices in a monorepo. The business is deliberately simple; the point is the
architecture, the integrations and the reliability. Every external provider is simulated.

## Stack

.NET 11, ASP.NET Core Minimal APIs, EF Core with SQL Server, Aspire 17, Redis, RabbitMQ, Mediator (CQRS),
FluentValidation, xUnit v3 on Microsoft Testing Platform, Shouldly, Testcontainers. Versions live only in
`Directory.Packages.props`.

## Commands

Docker must be running. Run from the repository root.

| Task | Command |
|---|---|
| Start everything | `aspire run` |
| Start one service | `aspire run -- --profile rides` (`all`, `accounts`, `files`, `fleet`, `rides`, `gateway`, `backoffice`) |
| Build | `dotnet build Rotamo.slnx` |
| Test | `dotnet test --solution Rotamo.slnx` |
| Format check | `dotnet format Rotamo.slnx --verify-no-changes` |
| Regenerate Compose | `dotnet tool restore`, then `dotnet aspire publish -o deploy/compose` |

Details: `docs/runbook/local-dev.md` and `CONTRIBUTING.md`.

## Layout

- `src/Platform/`: AppHost, ServiceDefaults and the one-shot Setup (databases, logins, migrations, broker topology).
- `src/BuildingBlocks/`: shared technical libraries, with no business rules.
- `src/Services/<Service>/`: its own `.slnx`, the projects (Domain, Application, Infrastructure.Data, API) and README.
- `src/Web/`: the Blazor back office for operators (port 5100): its own `.slnx` and project. Its tests are in `tests/Web/`.
- `src/Gateway/`: the YARP gateway, the only entry point for clients: its own `.slnx`, project and README. Its tests are in
  `tests/Gateway/`.
- `tests/`: every test project, in `BuildingBlocks/`, `Platform/` and `Services/<Service>/`. `src/` holds no tests. A
  service has `<Service>.UnitTests` (no Docker) and `<Service>.IntegrationTests` (Testcontainers); fakes used by both go
  in `<Service>.TestSupport`.
- `infra/` (Keycloak and OpenBao images), `deploy/compose/` (generated), `docs/` (ADRs go in `docs/adr/`).

## Architecture rules

- A service never references a project of another service; they talk only through APIs or events.
- One database and one SQL login per service. Only `Rotamo.Setup` applies migrations.
- Code common to services goes to BuildingBlocks (technical only), not copied between services.
- Aspire is the single source of truth; never edit the generated `docker-compose.yaml`.
- Use cases live in `Commands/<UseCase>` and `Queries/<UseCase>`; endpoints send through `IMediator`.
- No AutoMapper or other commercially licensed packages: mapping is manual.

## Code rules (mandatory)

- One type per `.cs` file, including nested types and test fakes. Fix an older violation when you notice it and say so.
- Folders by role, plural names; namespaces follow folders; nothing loose in a project root.
- Dependencies are named after their type (`IVehicleRepository vehicleRepository`, never `vehicles`).
- Declarations with two or more parameters have one parameter per line.
- An `if` with a one-line condition, a single one-line statement and no `else` has no braces; the statement goes on the
  next line.
- In a multi-line condition, `&&` and `||` end the line.
- Code comments are in English.
- Test methods are named `Method_WhenScenario_ShouldResult`; leave `WhenScenario` out when there is none.
- `TimeProvider` instead of `DateTime.UtcNow`; `Guid.CreateVersion7()`; no public setters on entities.
- Migrations come only from `dotnet ef migrations add` and are never edited.
- Create projects, solutions, references and packages with the `dotnet` CLI; never create folders with `mkdir`.
- Ask the maintainer before a new folder, project or package, or moving a type between layers, unless the approved
  plan of the task already includes it.

## Git and GitHub

- Everything on GitHub is in English, with specific titles that state a verifiable outcome.
- Ask for the maintainer's approval before **each** commit, push, pull request, tag, release and merge.
- Branch `<type>/<issue>-<slug>`, Conventional Commits, one pull request per story with `Closes #<issue>`.
- Squash merge with `--subject "<pull request title>"`, then post a progress comment on the issue.
- Milestones are releases and are never reopened.
