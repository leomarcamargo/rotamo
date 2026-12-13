namespace Rotamo.Accounts.Domain.Enums;

/// <summary>What an operator did to the status of an account.</summary>
public enum AccountStatusAction
{
    /// <summary>The operator blocked the account.</summary>
    Blocked,

    /// <summary>The operator lifted the block.</summary>
    Unblocked,
}
