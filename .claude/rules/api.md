---
paths:
  - "src/**/*.API/**"
---

# API

The API project only translates HTTP into a use case and back. A reference implementation is
`src/Services/Rides/Rotamo.Rides.API/Endpoints/RideEndpoints.cs`.

## Endpoints

- Minimal APIs, one static class per resource in `Endpoints/`, with an extension `Map<Resource>Endpoints` called from
  `Program.cs`.
- Routes are `MapGroup("/api/v1/<resources>")`, plural and lowercase. Changing or removing a route is a breaking
  change: mark the commit `!` and list it in the progress comment.
- A handler method takes the input, `IMediator` and `CancellationToken`, sends one command or query and returns. No
  business rule, no repository, no `try`/`catch`.
- Return `TypedResults` with a typed `Task<Ok<T>>`, `Created<T>` or `NoContent`. Creation sets the `Location`.
- Declare the errors the route can answer: `.ProducesValidationProblem()` and
  `.ProducesProblem(StatusCodes.Status404NotFound)` or `409`.
- Every handler method takes a `CancellationToken` and passes it on.
- A request body is a record in `Requests/`, named `<UseCase>Request`. Values that are not in the body (the account)
  are mapped to the command here. The command is not the request.

## Identity

- The group requires authorization (`.RequireAuthorization(...)`), and the shared security library
  (`Rotamo.Infrastructure.CrossCutting.Security`) validates the token: issuer, the audience of the API and the
  signature. User routes use the `account` or `operator` policy; service-to-service routes use the policy of their scope
  (`options.AddScopePolicy(Scopes.<Scope>, ClientIds.<Client>)` in `Program.cs`). Declare 401 and 403 on the group.
- The caller is the `ClaimsPrincipal` of the handler method. The account is `user.GetSubjectId()` (the `sub` claim,
  `Guid.Empty` when it is not a Guid, which the validator refuses with a 400). Do not read claims inside handlers: the account is a field of the command.
- A resource is always read and changed together with its owner. Another account's resource answers 404.

## Errors

- Handlers and the domain throw; `ApiExceptionHandler` answers: `ValidationException` is 400 with the errors by field,
  `EntityNotFoundException` is 404, `BusinessException` is 409, `ForbiddenException` is 403 (a blocked account) and
  `DependencyUnavailableException` is 503 (a service the operation needs did not answer). Do not build these responses by hand.
- A new kind of expected failure gets its own exception in `Rotamo.Domain.Core` and a case in the handler, with a test.

## Dependencies

- The project holds no HTTP client of another service. It registers the typed client of the Application in
  `Program.cs` (`AddHttpClient<IFleetClient, FleetClient>`); handlers take the interface (ADR 0015).
- Register OpenAPI and keep the `.http` file of the project in step with the routes: one request per route, with the
  headers and a body example.
