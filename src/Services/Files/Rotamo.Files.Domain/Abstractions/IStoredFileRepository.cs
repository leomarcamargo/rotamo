using Rotamo.Files.Domain.Entities;

namespace Rotamo.Files.Domain.Abstractions;

/// <summary>Stores the records of the files.</summary>
public interface IStoredFileRepository
{
    /// <summary>Adds a file and saves it.</summary>
    /// <param name="storedFile">The new file.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes when it is saved.</returns>
    Task AddAsync(
        StoredFile storedFile,
        CancellationToken cancellationToken);

    /// <summary>Finds a file, tracked so that it can be changed.</summary>
    /// <param name="id">The file.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The file, or <see langword="null"/> when there is none.</returns>
    Task<StoredFile?> FindByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <summary>Reads a file without tracking it, for the queries that do not change it.</summary>
    /// <param name="id">The file.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The file, or <see langword="null"/> when there is none.</returns>
    Task<StoredFile?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <summary>Reads several files at once, without tracking them.</summary>
    /// <param name="ids">The files.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The files that exist, in no particular order.</returns>
    Task<IReadOnlyList<StoredFile>> ListByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken);

    /// <summary>Lists the files of an owner in a folder that are not deleted, tracked so that they can be changed.</summary>
    /// <param name="ownerId">The owner.</param>
    /// <param name="folder">The folder.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The files, none when the owner has none.</returns>
    Task<IReadOnlyList<StoredFile>> ListLiveByOwnerAsync(
        Guid ownerId,
        string folder,
        CancellationToken cancellationToken);

    /// <summary>Lists the pending files whose time to be confirmed is over, tracked so that they can be changed.</summary>
    /// <param name="now">The current time.</param>
    /// <param name="take">How many files to return at most.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The expired files, the oldest first.</returns>
    Task<IReadOnlyList<StoredFile>> ListExpiredAsync(
        DateTimeOffset now,
        int take,
        CancellationToken cancellationToken);

    /// <summary>Lists the names of the blobs that a folder has a live record for, which is every record that is not deleted.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The blob names.</returns>
    Task<HashSet<string>> ListBlobNamesAsync(
        string folder,
        CancellationToken cancellationToken);

    /// <summary>Saves the changes made to the tracked files.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes when the changes are saved.</returns>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
