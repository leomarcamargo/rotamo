using Rotamo.Accounts.Domain.Enums;

namespace Rotamo.Accounts.Application.Dtos;

/// <summary>One entry of the status history of an account.</summary>
/// <param name="Id">The identifier of the entry.</param>
/// <param name="Action">What the operator did.</param>
/// <param name="Reason">Why the operator did it, when there is a reason.</param>
/// <param name="OperatorId">The operator who did it.</param>
/// <param name="OccurredAt">When it happened.</param>
public sealed record AccountStatusChangeDto(
    Guid Id,
    AccountStatusAction Action,
    string? Reason,
    Guid OperatorId,
    DateTimeOffset OccurredAt);
