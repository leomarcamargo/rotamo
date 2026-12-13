using Microsoft.EntityFrameworkCore;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Infrastructure.Data.Contexts;

namespace Rotamo.Accounts.Infrastructure.Data.Repositories;

/// <summary>The SQL Server implementation of <see cref="IAccountStatusChangeRepository"/>.</summary>
/// <param name="accountsDbContext">The database context.</param>
internal sealed class AccountStatusChangeRepository(AccountsDbContext accountsDbContext) : IAccountStatusChangeRepository
{
    /// <inheritdoc />
    public void Add(AccountStatusChange statusChange) => accountsDbContext.AccountStatusChanges.Add(statusChange);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<AccountStatusChange> Items, int TotalCount)> ListByAccountAsync(
        Guid accountId,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var query = accountsDbContext.AccountStatusChanges
            .AsNoTracking()
            .Where(statusChange => statusChange.AccountId == accountId);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(statusChange => statusChange.OccurredAt)
            .ThenByDescending(statusChange => statusChange.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
