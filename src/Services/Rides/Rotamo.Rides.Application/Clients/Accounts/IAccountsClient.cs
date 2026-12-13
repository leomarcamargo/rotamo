using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Rides.Application.Clients.Accounts;

/// <summary>The calls Rides makes to the Accounts service.</summary>
public interface IAccountsClient
{
    /// <summary>
    /// Asks whether an operator blocked an account. An account that Accounts answers that it does not know is not
    /// blocked.
    /// </summary>
    /// <param name="accountId">The account identifier.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><see langword="true"/> when the account is blocked.</returns>
    /// <exception cref="DependencyUnavailableException">Accounts did not answer properly, so the status is not known.</exception>
    Task<bool> IsBlockedAsync(
        Guid accountId,
        CancellationToken cancellationToken);
}
