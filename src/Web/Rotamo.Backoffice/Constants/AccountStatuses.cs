namespace Rotamo.Backoffice.Constants;

/// <summary>The statuses of an account, as the Accounts API names them.</summary>
public static class AccountStatuses
{
    /// <summary>The account may start rides.</summary>
    public const string Active = "Active";

    /// <summary>The account was blocked by an operator.</summary>
    public const string Blocked = "Blocked";

    /// <summary>All the statuses, for the filter.</summary>
    public static readonly IReadOnlyList<string> All = [Active, Blocked];
}
