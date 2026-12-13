using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;

namespace Rotamo.Accounts.UnitTests.Fakes;

/// <summary>A status history in memory.</summary>
public sealed class FakeAccountStatusChangeRepository : IAccountStatusChangeRepository
{
    /// <summary>Gets the entries that were added.</summary>
    public List<AccountStatusChange> Stored { get; } = [];

    public void Add(AccountStatusChange statusChange) => Stored.Add(statusChange);

    public Task<(IReadOnlyList<AccountStatusChange> Items, int TotalCount)> ListByAccountAsync(
        Guid accountId,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var matching = Stored
            .Where(statusChange => statusChange.AccountId == accountId)
            .OrderByDescending(statusChange => statusChange.OccurredAt)
            .ToList();

        return Task.FromResult<(IReadOnlyList<AccountStatusChange>, int)>(([.. matching.Skip(skip).Take(take)], matching.Count));
    }
}
