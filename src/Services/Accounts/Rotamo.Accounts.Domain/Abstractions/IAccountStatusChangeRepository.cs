using Rotamo.Accounts.Domain.Entities;

namespace Rotamo.Accounts.Domain.Abstractions;

/// <summary>Stores the status history of the accounts.</summary>
public interface IAccountStatusChangeRepository
{
    /// <summary>
    /// Marks an entry for insertion. It is saved with the next <see cref="IAccountRepository.SaveChangesAsync"/>, in the
    /// same transaction as the account.
    /// </summary>
    /// <param name="statusChange">The new entry.</param>
    void Add(AccountStatusChange statusChange);

    /// <summary>Lists one page of the history of an account, the most recent first.</summary>
    /// <param name="accountId">The account.</param>
    /// <param name="skip">How many entries to skip.</param>
    /// <param name="take">How many entries to return.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The entries of the page and how many entries the account has in total.</returns>
    Task<(IReadOnlyList<AccountStatusChange> Items, int TotalCount)> ListByAccountAsync(
        Guid accountId,
        int skip,
        int take,
        CancellationToken cancellationToken);
}
