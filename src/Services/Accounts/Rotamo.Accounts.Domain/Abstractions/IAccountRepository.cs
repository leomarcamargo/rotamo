using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Domain.Enums;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Domain.Abstractions;

/// <summary>Stores the accounts.</summary>
public interface IAccountRepository
{
    /// <summary>Finds an account to change it. The entity is tracked.</summary>
    /// <param name="id">The account identifier.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The account, or <see langword="null"/> when it does not exist.</returns>
    Task<Account?> FindByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <summary>Reads an account that will not be changed.</summary>
    /// <param name="id">The account identifier.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The account, or <see langword="null"/> when it does not exist.</returns>
    Task<Account?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <summary>Tells whether an account exists, without loading it.</summary>
    /// <param name="id">The account identifier.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><see langword="true"/> when the account exists.</returns>
    Task<bool> ExistsAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <summary>Lists one page of accounts, the most recent first.</summary>
    /// <param name="status">Only this status, when given.</param>
    /// <param name="skip">How many accounts to skip.</param>
    /// <param name="take">How many accounts to return.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The accounts of the page and how many accounts match in total.</returns>
    Task<(IReadOnlyList<Account> Items, int TotalCount)> ListAsync(
        AccountStatus? status,
        int skip,
        int take,
        CancellationToken cancellationToken);

    /// <summary>Lists the names of the photo blobs that accounts point at.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The blob names, inside the photo container.</returns>
    Task<IReadOnlySet<string>> ListPhotoBlobNamesAsync(CancellationToken cancellationToken);

    /// <summary>Adds an account and saves it.</summary>
    /// <param name="account">The new account.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes when the account is saved.</returns>
    /// <exception cref="BusinessException">The account already exists.</exception>
    Task AddAsync(
        Account account,
        CancellationToken cancellationToken);

    /// <summary>Marks an account for removal. It is removed on the next save.</summary>
    /// <param name="account">The account to remove.</param>
    void Remove(Account account);

    /// <summary>Saves the changes.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes when the changes are saved.</returns>
    /// <exception cref="BusinessException">The account was changed by another request.</exception>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
