using Microsoft.EntityFrameworkCore;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Infrastructure.Data.Contexts;

namespace Rotamo.Accounts.Infrastructure.Data.Repositories;

/// <summary>The SQL Server implementation of <see cref="IFileDeletionRepository"/>.</summary>
/// <param name="accountsDbContext">The database context.</param>
internal sealed class FileDeletionRepository(AccountsDbContext accountsDbContext) : IFileDeletionRepository
{
    /// <inheritdoc />
    public void Add(FileDeletion fileDeletion) => accountsDbContext.FileDeletions.Add(fileDeletion);

    /// <inheritdoc />
    public async Task<IReadOnlyList<FileDeletion>> ListPendingAsync(
        int take,
        CancellationToken cancellationToken) =>
        await accountsDbContext.FileDeletions
            .AsNoTracking()
            .OrderBy(fileDeletion => fileDeletion.RequestedAt)
            .ThenBy(fileDeletion => fileDeletion.FileId)
            .Take(take)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task RemoveAsync(
        Guid fileId,
        CancellationToken cancellationToken) =>
        await accountsDbContext.FileDeletions
            .Where(fileDeletion => fileDeletion.FileId == fileId)
            .ExecuteDeleteAsync(cancellationToken);
}
