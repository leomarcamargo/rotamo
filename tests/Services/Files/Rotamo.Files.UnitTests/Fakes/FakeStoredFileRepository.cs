using Rotamo.Files.Domain.Abstractions;
using Rotamo.Files.Domain.Entities;
using Rotamo.Files.Domain.Enums;

namespace Rotamo.Files.UnitTests.Fakes;

/// <summary>The records of the files in memory. Entities are kept by reference, so a change shows without a save.</summary>
public sealed class FakeStoredFileRepository : IStoredFileRepository
{
    /// <summary>Gets the files that were added.</summary>
    public List<StoredFile> Stored { get; } = [];

    /// <summary>Gets how many times the changes were saved.</summary>
    public int SaveCount { get; private set; }

    public Task AddAsync(
        StoredFile storedFile,
        CancellationToken cancellationToken)
    {
        Stored.Add(storedFile);
        return Task.CompletedTask;
    }

    public Task<StoredFile?> FindByIdAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        Task.FromResult(Stored.FirstOrDefault(storedFile => storedFile.Id == id));

    public Task<StoredFile?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        FindByIdAsync(id, cancellationToken);

    public Task<IReadOnlyList<StoredFile>> ListByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<StoredFile>>([.. Stored.Where(storedFile => ids.Contains(storedFile.Id))]);

    public Task<IReadOnlyList<StoredFile>> ListLiveByOwnerAsync(
        Guid ownerId,
        string folder,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<StoredFile>>(
            [.. Stored.Where(storedFile =>
                storedFile.OwnerId == ownerId &&
                storedFile.Folder == folder &&
                storedFile.Status != FileStatus.Deleted)]);

    public Task<IReadOnlyList<StoredFile>> ListExpiredAsync(
        DateTimeOffset now,
        int take,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<StoredFile>>(
            [.. Stored
                .Where(storedFile => storedFile.IsExpired(now))
                .OrderBy(storedFile => storedFile.ExpiresAt)
                .Take(take)]);

    public Task<HashSet<string>> ListBlobNamesAsync(
        string folder,
        CancellationToken cancellationToken) =>
        Task.FromResult(Stored.Where(storedFile => storedFile.Folder == folder && storedFile.Status != FileStatus.Deleted).Select(storedFile => storedFile.BlobName).ToHashSet());

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;
        return Task.CompletedTask;
    }
}
