---
name: new-endpoint
description: Add an HTTP endpoint to a service - command or query, handler, validator, request, route, .http entry and tests. Use when a story adds or changes a route of Fleet, Rides or a later service.
---

# Add an endpoint

The structure below is the one of the Rides endpoints. Open the closest existing use case and copy its shape:

- a command that changes state: `Commands/StartRide`, `Commands/FinishRide`;
- a query that reads: `Queries/GetRideById`, `Queries/GetMyRides` (paged).

Replace `Rides` and `Ride` with the service and the subject. Read `.claude/rules/api.md`, `domain.md` and
`testing.md` first. Do not add a folder or project that the approved plan does not name.

## 1. Decide the contract

- Verb and route under `/api/v1/<resources>`. A route that changes or removes an existing one is breaking: use `!` in
  the commit and say so in the progress comment.
- Command (changes state, `PATCH` or `POST`) or query (reads, `GET`).
- The answers: 200 or 201 with a body, 400 for invalid input, 404 for a missing resource, 409 for a refused rule.

## 2. Application: the use case

Everything lives in `Rotamo.<Service>.Application/Commands/<UseCase>/` or `Queries/<UseCase>/`, one type per file:

1. `<UseCase>Command.cs` or `<UseCase>Query.cs`: a `sealed record` that implements `IRequest<TResponse>`, with every
   input as a parameter, one per line, including the owner (`AccountId` in Rides) when the resource has one. Fleet vehicles
   have no owner. Document each parameter.
2. `<UseCase>CommandValidator.cs` (`<UseCase>QueryValidator.cs` for a query): an `AbstractValidator<T>` with one
   `RuleFor` per input (`NotEmpty()` for ids, limits for numbers and strings). `ValidationBehavior` runs it before the handler; do not validate again inside.
3. `<UseCase>CommandHandler.cs` (`<UseCase>QueryHandler.cs` for a query): `IRequestHandler<TRequest, TResponse>` with
   a primary constructor that takes the repository, `TimeProvider`, the client interfaces and the services it needs,
   each named after its type.
   - Load with the repository, owner included, and throw `EntityNotFoundException(nameof(Entity), id)` when missing.
   - Call the entity method; the entity refuses invalid transitions with `BusinessException`.
   - Save, then do side effects that must not undo the saved state (`IVehicleReleaseService.TryReleaseAsync`).
   - Return `entity.ToDto()`.
   - A query handler uses the read-only repository method (`GetByIdAsync`, no tracking), never `FindByIdAsync`.
4. A new DTO goes in `Dtos/` and its mapping in `Mappings/` (manual, no AutoMapper). A new repository method goes in
   the Domain contract (`IRideRepository`) and in the Infrastructure.Data repository.
5. A flow that races (one active ride per vehicle and account) also follows `.claude/rules/concurrency.md`.

Mediator and the validators are discovered by `Add<Service>Application`; no registration is needed for a handler that
sits in the Application assembly.

## 3. API: the route

In `Rotamo.<Service>.API`:

1. A body goes in `Requests/<UseCase>Request.cs`, a `sealed record` that does not carry the owner.
2. In `Endpoints/<Resource>Endpoints.cs`, add the route in `Map<Resource>Endpoints`:

   ```csharp
   rides.MapPatch("/{id:guid}/finish", FinishAsync)
       .ProducesValidationProblem()
       .ProducesProblem(StatusCodes.Status404NotFound)
       .ProducesProblem(StatusCodes.Status409Conflict);
   ```

3. Add the handler method: `TypedResults`, `IMediator`, `CancellationToken`, the owner from `user.GetSubjectId()`
   (a `ClaimsPrincipal user` parameter) when the resource has one, and nothing else. Creation returns `Created<T>` with the `Location` of the new resource.
4. Authorization policy: `.RequireAuthorization(SecurityPolicies.Account)` (or `Operator`) on the group for user
   routes; `.RequireAuthorization(Scopes.<Scope>)` for a route that another service calls, with the scope registered
   in `Program.cs` by `AddScopePolicy` (and its allowed client, when only one service may call it). Add tests for 401
   (no token), 403 (wrong role, scope or client) and a token for another API (401). The test factory trusts the tokens of
   `TestTokenIssuer` (`Rotamo.Security.TestSupport`).
5. Add one request to `Rotamo.<Service>.API.http`, with the `Authorization` header and a body example, in the order of the routes.

## 4. Tests

Names follow `Method_WhenScenario_ShouldResult`; in endpoint tests `Method` is the use case.

- `tests/Services/<Service>/<Service>.UnitTests/Commands/` or `Queries/`: the handler with the fakes in `Fakes/`: the
  happy path, a missing resource, each refused rule and each side effect (see `StartRideCommandHandlerTests`).
- A validator test for each rule when the rule is not trivial.
- Entity transitions in `Entities/` when the entity changed.
- `<Service>.IntegrationTests/Endpoints/`: the route through the API and the real database: the success status and
  body, 400 for a missing input, 404, 409, and that another owner cannot reach the resource
  (see `RideEndpointTests`, which uses `RidesApiFactory` and the fake Fleet handler).
- A race or an external call that can fail: concurrency or failure tests as in `testing.md`.

## 5. Check

1. `dotnet build Rotamo.slnx` and `dotnet test --solution src/Services/<Service>/Rotamo.<Service>.slnx`.
2. Give the changed files to the `code-conventions-reviewer` agent.
3. Run the `verify` skill before presenting the change.
4. If the model changed, run `add-migration`.
