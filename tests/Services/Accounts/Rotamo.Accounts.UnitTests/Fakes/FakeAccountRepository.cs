using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Domain.Enums;

namespace Rotamo.Accounts.UnitTests.Fakes;

/// <summary>An account repository in memory. Every read returns the stored instance, which is enough for these tests.</summary>
public sealed class FakeAccountRepository : IAccountRepository
{
    /// <summary>Gets the accounts that are stored.</summary>
    public List<Account> Stored { get; } = [];

    /// <summary>Gets or sets what <see cref="AddAsync"/> throws, as when the account already exists.</summary>
    public Exception? AddFailure { get; set; }

    /// <summary>Gets or sets what <see cref="SaveChangesAsync"/> throws, as a conflicting update does.</summary>
    public Exception? SaveFailure { get; set; }

    public Task<Account?> FindByIdAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        Task.FromResult(Stored.FirstOrDefault(account => account.Id == id));

    public Task<Account?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        Task.FromResult(Stored.FirstOrDefault(account => account.Id == id));

    public Task<bool> ExistsAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        Task.FromResult(Stored.Any(account => account.Id == id));

    public Task<(IReadOnlyList<Account> Items, int TotalCount)> ListAsync(
        AccountStatus? status,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var matching = Stored.Where(account => status is null || account.Status == status).ToList();
        return Task.FromResult<(IReadOnlyList<Account>, int)>(([.. matching.Skip(skip).Take(take)], matching.Count));
    }

    public Task<IReadOnlySet<string>> ListPhotoBlobNamesAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<string>>(
            Stored.Select(account => account.PhotoBlobName).OfType<string>().ToHashSet(StringComparer.Ordinal));

    public Task AddAsync(
        Account account,
        CancellationToken cancellationToken)
    {
        if (AddFailure is not null)
            return Task.FromException(AddFailure);

        Stored.Add(account);
        return Task.CompletedTask;
    }

    public void Remove(Account account) => Stored.Remove(account);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        SaveFailure is null ? Task.CompletedTask : Task.FromException(SaveFailure);
}
