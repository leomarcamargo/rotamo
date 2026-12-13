using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Domain.Enums;
using Rotamo.Accounts.Infrastructure.Data.Contexts;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Infrastructure.Data.Repositories;

/// <summary>The SQL Server implementation of <see cref="IAccountRepository"/>.</summary>
/// <param name="accountsDbContext">The database context.</param>
internal sealed class AccountRepository(AccountsDbContext accountsDbContext) : IAccountRepository
{
    // SQL Server error numbers of a duplicate in a unique index and in a unique or primary key constraint.
    private const int DuplicateIndexKey = 2601;
    private const int DuplicateConstraintKey = 2627;

    /// <inheritdoc />
    public Task<Account?> FindByIdAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        accountsDbContext.Accounts.FirstOrDefaultAsync(account => account.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<Account?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        accountsDbContext.Accounts.AsNoTracking().FirstOrDefaultAsync(account => account.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<bool> ExistsAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        accountsDbContext.Accounts.AnyAsync(account => account.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<Account> Items, int TotalCount)> ListAsync(
        AccountStatus? status,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var query = accountsDbContext.Accounts.AsNoTracking();

        if (status is not null)
            query = query.Where(account => account.Status == status);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(account => account.CreatedAt)
            .ThenByDescending(account => account.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    /// <inheritdoc />
    public async Task<IReadOnlySet<string>> ListPhotoBlobNamesAsync(CancellationToken cancellationToken)
    {
        var photos = await accountsDbContext.Accounts
            .AsNoTracking()
            .Where(account => account.PhotoVersion != null && account.PhotoExtension != null)
            .Select(account => new { account.Id, Version = account.PhotoVersion!.Value, Extension = account.PhotoExtension! })
            .ToListAsync(cancellationToken);

        return photos
            .Select(photo => Account.BlobNameOf(photo.Id, photo.Version, photo.Extension))
            .ToHashSet(StringComparer.Ordinal);
    }

    /// <inheritdoc />
    public async Task AddAsync(
        Account account,
        CancellationToken cancellationToken)
    {
        accountsDbContext.Accounts.Add(account);
        await SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void Remove(Account account) => accountsDbContext.Accounts.Remove(account);

    /// <inheritdoc />
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await accountsDbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            accountsDbContext.ChangeTracker.Clear();
            throw new BusinessException("The account was changed by another request. Try again");
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: DuplicateIndexKey or DuplicateConstraintKey })
        {
            accountsDbContext.ChangeTracker.Clear();
            throw new BusinessException("An account with this identifier or e-mail already exists");
        }
    }
}
