---
paths:
  - "src/**/*.Domain/**"
---

# Domain

The Domain project holds entities, enums and repository contracts. It has no reference to Application, EF Core,
HTTP or any provider.

## Entities

- The entity is the only way to change its state. Properties have `private set`; there are no public setters.
- A private parameterless constructor serves EF Core. Creation goes through a static factory that checks its inputs
  (`Ride.Request`, which refuses an empty vehicle or account).
- State changes are methods named after the business action (`Start`, `Finish`, `Cancel`, `Fail`), never `SetStatus`.
  Each one checks the current state first and throws `BusinessException` when the transition is not allowed.
- The state machine is explicit: every allowed transition is written in the method that performs it. An `Ensure...`
  method (`EnsureCanFinish`) lets a caller refuse before it gathers data for the transition.
- Argument errors (`ArgumentException`, `ArgumentOutOfRangeException`) are for a caller that broke the contract.
  `BusinessException` is for a valid request that the rules refuse. The API turns the second into a 409.
- A missing entity is `EntityNotFoundException`, thrown by the handler, not by the entity.
- Entities derive from `AuditableEntity`; one that takes concurrent writes also implements `IVersioned`
  (`rowversion`).

## Time and identity

- Time comes from a `TimeProvider` passed to the method that needs it. Never `DateTime.UtcNow` or
  `DateTimeOffset.UtcNow`.
- New identifiers are `Guid.CreateVersion7()`, created by the factory.

## Rules the database holds

- A rule that must never break under concurrency is also a unique index, a filtered unique index or a conditional
  update in the Infrastructure project. The entity check gives a clear message; the index is the guarantee
  (`IX_Rides_VehicleId_Active`, `IX_Rides_AccountId_Active`).
- Do not rely on a read followed by a write to protect such a rule.

## Tests

- Every transition has a unit test for the allowed path and for each refused state, in `<Service>.UnitTests/Entities/`
  with a fake `TimeProvider` (see `RideTests`).
