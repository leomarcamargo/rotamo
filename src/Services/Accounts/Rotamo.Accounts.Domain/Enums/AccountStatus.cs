namespace Rotamo.Accounts.Domain.Enums;

/// <summary>Whether an account may use the service.</summary>
public enum AccountStatus
{
    /// <summary>The account may start rides.</summary>
    Active,

    /// <summary>An operator blocked the account: it cannot start rides.</summary>
    Blocked,
}
