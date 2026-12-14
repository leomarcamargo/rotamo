---
paths:
  - "tests/**"
---

# Testing

xUnit v3 on Microsoft Testing Platform, Shouldly for assertions, Testcontainers for real dependencies. Test names
follow `code-organization.md`.

## Layout

- `tests/Services/<Service>/<Service>.UnitTests`: no Docker, no network. Entities, handlers, validators, services,
  architecture tests. Folders mirror the code under test (`Entities/`, `Commands/`, `Services/`, `Architecture/`).
- `<Service>.IntegrationTests`: SQL Server and Redis in containers, the API in memory (`WebApplicationFactory`).
  `Endpoints/`, `Repositories/`, `Fixtures/` (the factory and helpers), `Fakes/`.
- `<Service>.TestSupport`: fakes used by both projects (the lock fakes of Rides).
- `tests/BuildingBlocks/` and `tests/Platform/` follow the same split.
- A fixture starts SQL Server with `SqlServerContainers.StartAsync()` from `tests/BuildingBlocks/Rotamo.Testing.Containers`,
  never with its own `MsSqlBuilder`: the helper starts the container again (3 attempts) when it exits while it starts,
  which happens now and then on a loaded CI runner. The field is assigned in `InitializeAsync`, and `DisposeAsync`
  checks it for `null`.
- Fakes live in `Fakes/`, one type per file, and are hand-written. A fake of another service is an
  `HttpMessageHandler` behind the real typed client (`FakeFleetHandler`), so the client is exercised too.

## What to test

- Every use case: a unit test of the handler for the happy path and each refusal, and an endpoint test for the status
  codes (201/200, 400, 404, 409) and the body.
- Every validator rule that is not trivial: `NotEmpty()` on an id needs no test of its own, because the endpoint test
  for 400 covers it.
- Every entity transition, allowed and refused.
- A new route in the `.http` file is not a test; it needs endpoint tests.

## Writing tests

- Time is a fake `TimeProvider`, never the clock. Identifiers are created in the test.
- Use `TestContext.Current.CancellationToken` for every async call.
- Assert the outcome (status, stored state), not the internals. Read the database directly when the claim is about
  what was stored.
- Tests share a class fixture, so each test creates its own data (new vehicle, new account) and none depends on order.
- Integration tests never depend on a developer's local database or on `aspire run`.

## Concurrency tests

- Use `RideLoad`: it builds all the requests first and releases them together through a gate, then returns every
  status code. It covers concurrent ride starts; for another route, extend it with the same gate instead of writing
  `Task.Run` loops.
- Assert three things: the status codes (exactly one success, the rest 409), the count of active rides straight from the
  database (`RideLoad.CountActiveAsync`), and the side effects (refused vehicles are `Available` again).
- Run each rule with Redis up and with Redis stopped in the middle of the test. With Redis stopped the database alone
  must keep the rule.
- A flaky concurrency test is a bug in the code or in the test. Do not add retries or delays to hide it; run the suite
  several times before you present it.

## Architecture tests

- Rules that the compiler does not check go in `Architecture/` (`ClientIsolationTests` fails if a constructor takes a
  client class). Add one when you add a rule that code can quietly break.
