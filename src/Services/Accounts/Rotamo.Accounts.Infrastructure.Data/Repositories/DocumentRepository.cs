using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Infrastructure.Data.Contexts;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Infrastructure.Data.Repositories;

/// <summary>The SQL Server implementation of <see cref="IDocumentRepository"/>.</summary>
/// <param name="accountsDbContext">The database context.</param>
/// <param name="timeProvider">The clock, for the rows that a bulk update changes without the audit interceptor.</param>
internal sealed class DocumentRepository(
    AccountsDbContext accountsDbContext,
    TimeProvider timeProvider) : IDocumentRepository
{
    // SQL Server error numbers of a duplicate in a unique index, in a unique or primary key constraint, and of a foreign
    // key violation.
    private const int DuplicateIndexKey = 2601;
    private const int DuplicateConstraintKey = 2627;
    private const int ForeignKeyViolation = 547;

    /// <inheritdoc />
    public async Task<IReadOnlyList<Document>> ListByAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken) =>
        await accountsDbContext.Documents
            .AsNoTracking()
            .Include(document => document.Parameters)
            .Where(document => document.AccountId == accountId)
            .OrderByDescending(document => document.SubmittedAt)
            .ThenByDescending(document => document.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task AddAsync(
        Document document,
        CancellationToken cancellationToken)
    {
        // The context retries transient failures, so a transaction of our own has to run inside its execution strategy.
        var strategy = accountsDbContext.Database.CreateExecutionStrategy();

        try
        {
            await strategy.ExecuteAsync(async () =>
            {
                // A retry starts from a clean tracker, so the document is not added twice.
                accountsDbContext.ChangeTracker.Clear();
                await using var transaction = await accountsDbContext.Database.BeginTransactionAsync(cancellationToken);

                // The previous document goes first, so the unique index of the current one never sees two.
                await SupersedeCurrentAsync(document, cancellationToken);

                accountsDbContext.Documents.Add(document);
                await accountsDbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            });
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: ForeignKeyViolation })
        {
            accountsDbContext.ChangeTracker.Clear();
            throw new EntityNotFoundException(nameof(Account), document.AccountId);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: DuplicateIndexKey or DuplicateConstraintKey })
        {
            accountsDbContext.ChangeTracker.Clear();
            throw new BusinessException("The documents of the account were changed by another request. Try again");
        }
    }

    private async Task SupersedeCurrentAsync(
        Document document,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        await accountsDbContext.Documents
            .Where(other =>
                other.AccountId == document.AccountId &&
                other.Type == document.Type &&
                other.SupersededAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(other => other.SupersededAt, document.SubmittedAt)
                    .SetProperty(other => other.UpdatedAt, now),
                cancellationToken);
    }
}
