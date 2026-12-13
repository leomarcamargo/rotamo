using Microsoft.EntityFrameworkCore;
using Rotamo.Files.Domain.Abstractions;
using Rotamo.Files.Domain.Entities;
using Rotamo.Files.Domain.Enums;
using Rotamo.Files.Infrastructure.Data.Contexts;

namespace Rotamo.Files.Infrastructure.Data.Repositories;

/// <summary>The SQL Server implementation of <see cref="IStoredFileRepository"/>.</summary>
/// <param name="filesDbContext">The database context.</param>
internal sealed class StoredFileRepository(FilesDbContext filesDbContext) : IStoredFileRepository
{
    /// <inheritdoc />
    public async Task AddAsync(
        StoredFile storedFile,
        CancellationToken cancellationToken)
    {
        filesDbContext.Files.Add(storedFile);
        await filesDbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<StoredFile?> FindByIdAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        filesDbContext.Files.FirstOrDefaultAsync(storedFile => storedFile.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<StoredFile?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        filesDbContext.Files.AsNoTracking().FirstOrDefaultAsync(storedFile => storedFile.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<StoredFile>> ListByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken) =>
        await filesDbContext.Files
            .AsNoTracking()
            .Where(storedFile => ids.Contains(storedFile.Id))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<StoredFile>> ListLiveByOwnerAsync(
        Guid ownerId,
        string folder,
        CancellationToken cancellationToken) =>
        await filesDbContext.Files
            .Where(storedFile =>
                storedFile.OwnerId == ownerId &&
                storedFile.Folder == folder &&
                storedFile.Status != FileStatus.Deleted)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<StoredFile>> ListExpiredAsync(
        DateTimeOffset now,
        int take,
        CancellationToken cancellationToken) =>
        await filesDbContext.Files
            .Where(storedFile => storedFile.Status == FileStatus.Pending && storedFile.ExpiresAt <= now)
            .OrderBy(storedFile => storedFile.ExpiresAt)
            .Take(take)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<HashSet<string>> ListBlobNamesAsync(
        string folder,
        CancellationToken cancellationToken)
    {
        var blobNames = await filesDbContext.Files
            .AsNoTracking()
            .Where(storedFile => storedFile.Folder == folder && storedFile.Status != FileStatus.Deleted)
            .Select(storedFile => storedFile.BlobName)
            .ToListAsync(cancellationToken);

        return [.. blobNames];
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        filesDbContext.SaveChangesAsync(cancellationToken);
}
