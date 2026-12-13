using Rotamo.Accounts.Domain.Enums;

namespace Rotamo.Accounts.Domain.Entities;

/// <summary>One entry of the status history of an account. Entries are only added, never changed or removed.</summary>
public sealed class AccountStatusChange
{
    // Used by Entity Framework.
    private AccountStatusChange()
    {
    }

    /// <summary>The identifier of the entry.</summary>
    public Guid Id { get; private set; }

    /// <summary>The account whose status changed.</summary>
    public Guid AccountId { get; private set; }

    /// <summary>What the operator did.</summary>
    public AccountStatusAction Action { get; private set; }

    /// <summary>Why the operator did it. Blocking requires a reason; lifting a block has none.</summary>
    public string? Reason { get; private set; }

    /// <summary>The operator who did it, which is the <c>sub</c> claim of the token.</summary>
    public Guid OperatorId { get; private set; }

    /// <summary>When it happened.</summary>
    public DateTimeOffset OccurredAt { get; private set; }

    /// <summary>Records a change of status. Only <see cref="Account"/> creates entries, when it changes its status.</summary>
    /// <param name="accountId">The account whose status changed.</param>
    /// <param name="action">What the operator did.</param>
    /// <param name="reason">Why the operator did it, when there is a reason.</param>
    /// <param name="operatorId">The operator.</param>
    /// <param name="occurredAt">When it happened.</param>
    /// <returns>The new entry.</returns>
    internal static AccountStatusChange Record(
        Guid accountId,
        AccountStatusAction action,
        string? reason,
        Guid operatorId,
        DateTimeOffset occurredAt) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            AccountId = accountId,
            Action = action,
            Reason = reason,
            OperatorId = operatorId,
            OccurredAt = occurredAt,
        };
}
