using Rotamo.Rides.Application.Clients.Accounts;

namespace Rotamo.Rides.UnitTests.Fakes;

/// <summary>An Accounts client whose answer the test chooses.</summary>
public sealed class FakeAccountsClient : IAccountsClient
{
    /// <summary>Gets or sets whether the account is blocked.</summary>
    public bool Blocked { get; set; }

    /// <summary>Gets or sets what the call throws, as when Accounts is unreachable.</summary>
    public Exception? Failure { get; set; }

    /// <summary>Gets how many times the status was asked.</summary>
    public int Calls { get; private set; }

    public Task<bool> IsBlockedAsync(
        Guid accountId,
        CancellationToken cancellationToken)
    {
        Calls++;
        return Failure is null ? Task.FromResult(Blocked) : Task.FromException<bool>(Failure);
    }
}
