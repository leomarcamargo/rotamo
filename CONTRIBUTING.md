# Contributing to Rotamo

This document describes how work flows from an issue to `main`. Everything that goes to GitHub (issues, branches, commits, pull requests, code and ADRs) is written in English.

## Backlog

- **Releases** are GitHub milestones named `v<major>.<minor> · <Name>` (for example `v0.1 · Foundation`). A closed release is never reopened; later work goes to the next release.
- **Epics** (`type:epic`) group a feature. **Stories** (`type:story`) are sub-issues of an epic and are the unit of delivery.
- **One story = one branch = one pull request.**

## Branches

Pattern: `<type>/<issue>-<short-slug>`, lowercase kebab-case, created from `main`.

| Example | Meaning |
|---|---|
| `build/2-repo-skeleton` | Build setup for issue #2 |
| `feat/15-vehicle-reservations` | Feature for issue #15 |
| `test/19-concurrency-tests` | Tests for issue #19 |

The `<type>` is one of the commit types below.

## Commits

Commits follow [Conventional Commits](https://www.conventionalcommits.org/):

```
<type>(<scope>): <summary> (#<issue>)

<body: why the change was made>
```

- The summary is imperative, lowercase, has no trailing period, and the whole first line is at most 72 characters.
- The body explains **why**, not what (the diff shows what).
- A breaking change adds `!` after the scope (`feat(rides)!: ...`) and a `BREAKING CHANGE:` footer.

Example: `feat(fleet): add idempotent vehicle reservations (#15)`

### Types

| Type | Use for |
|---|---|
| `feat` | A new capability |
| `fix` | A bug fix |
| `refactor` | A code change that neither fixes a bug nor adds a capability |
| `perf` | A performance improvement |
| `test` | Adding or fixing tests |
| `docs` | Documentation only |
| `build` | Build system, SDK, packages, repository layout |
| `ci` | CI workflows |
| `chore` | Maintenance that fits no other type |

### Scopes

The scope is the area of the change, in kebab-case:

`platform`, `building-blocks`, `fleet`, `rides`, `accounts`, `files`, `billing`, `payments`, `notifications`, `gateway`, `backoffice`, `messaging`, `integrations`, `simulator`, `ci`, `ai`, `docs`.

## Code organization

These rules apply to every C# project, except `Rotamo.AppHost` and `Rotamo.ServiceDefaults`, which are standard Aspire projects that are not expected to grow.

- **One type per file**, named after the type. This includes small helpers and test fakes; do not nest them.
- **Nothing loose in the project root** besides the entry point (`Program.cs`) and the project file.
- **Folders by role, always in the plural**: interfaces in an `Abstractions/` folder inside the folder of their subject, option classes in `Options/`, extension methods in `Extensions/`, enums in `Enums/`, and one folder per responsibility for the rest (`Databases/`, `Brokers/`, `Interceptors/`, ...).
- **`Rotamo.Infrastructure.Core` is the exception: folders by context** (`Correlations/`, `Storages/`). The contract, implementation and enums of one subject stay together.
- **Namespaces follow folders.**
- **Test projects mirror the folders** of the code they test, with fakes in `Fakes/`.

## Code style

- **Declarations with two or more parameters have one parameter per line.** Calls and lambdas are not affected.
- In a multi-line condition, **`&&` and `||` end the line**.
- **Comments are in English**, including XML documentation.
- **Test methods are named `Method_WhenScenario_ShouldResult`**, each part in PascalCase, as in `StartRide_WhenTheVehicleIsLocked_ShouldReturnConflict`. `Method` is the member under test, or the use case in endpoint tests; `WhenScenario` is left out when there is none.
- **Migrations come only from `dotnet ef migrations add`** and are never edited. To change one, change the model and generate it again.
- **Projects, solutions, references and packages are created with the `dotnet` CLI**, not written by hand, and folders are not created with `mkdir`.
- **Agree on structural changes first**: a new folder, project or package, or moving a type between layers.

AI coding assistants follow the same rules, from [`AGENTS.md`](AGENTS.md).

## Pull requests

- One pull request per story, opened from the story branch to `main`.
- The **title follows the commit format**, because it becomes the commit message on `main`. The `pr-validation` workflow rejects titles that do not match.
- The body contains `Closes #<issue>` and the definition-of-done checklist from the [pull request template](.github/pull_request_template.md).
- The `pr-validation` check must pass before merging (see [Continuous integration](#continuous-integration)).
- Dependabot pull requests are the exception to the title format: they have no issue to reference and may pass 72 characters.

## Merging

Pull requests are merged with **squash merge**, so `main` has exactly one commit per story, with the pull request title as its message. Force pushes to `main` are not allowed.

## Continuous integration

`pr-validation` is the only required check. It validates the title, calls the workflows below and fails when any of them fails.

| Workflow | Runs when a pull request changes | What it does |
|---|---|---|
| `building-blocks.yml` | `src/BuildingBlocks/`, `tests/BuildingBlocks/`, build files | Build and tests of the shared libraries |
| `service-fleet.yml`, `service-rides.yml`, `service-gateway.yml`, `service-backoffice.yml` | The service and its tests, the shared libraries and their tests, `Rotamo.ServiceDefaults`, build files | Build, tests and the container image as an artifact |
| `system.yml` | Anything | Full build, platform tests, formatting, licenses and license report, vulnerable packages, Compose file and Compose smoke test |

Build files are `Directory.*`, `global.json`, `.editorconfig`, `.config/` and the workflows and actions themselves. A push to `main` runs everything.

A new service adds its workflow and, in `pr-validation.yml`, its filter, its job and that job in the `needs` of `pr-validation`.

### Licenses

Only the licenses in [`.github/licenses/allowed-licenses.json`](.github/licenses/allowed-licenses.json) are accepted. [`package-overrides.json`](.github/licenses/package-overrides.json) states the license of the packages that do not declare it as an expression. Each entry is bound to one version: after an update, read the license of the new version before changing the entry.

The two `LicenseRef-Microsoft-*` entries are accepted exceptions. They are proprietary native libraries that come with `Microsoft.Data.SqlClient`.

[`docs/licenses.md`](docs/licenses.md) lists every package and its license, without versions. When a package is added or removed, or a license changes, run `pwsh -File .github/licenses/update-report.ps1` and commit the result; CI fails otherwise.

## Local checks

Run the main checks before opening a pull request. The tests need Docker:

```shell
dotnet restore Rotamo.slnx
dotnet build Rotamo.slnx --no-restore
dotnet test --solution Rotamo.slnx --no-build
dotnet format Rotamo.slnx --verify-no-changes
dotnet tool restore
dotnet nuget-license --input Rotamo.slnx --include-transitive --error-only --allowed-license-types .github/licenses/allowed-licenses.json --override-package-information .github/licenses/package-overrides.json
pwsh -File .github/licenses/update-report.ps1
dotnet aspire publish -o deploy/compose
```

The last two commands must leave no change to commit, unless the pull request changes packages or the AppHost.

Warnings are treated as errors (`Directory.Build.props`), and package versions are managed centrally in `Directory.Packages.props`: project files reference packages without a version.
