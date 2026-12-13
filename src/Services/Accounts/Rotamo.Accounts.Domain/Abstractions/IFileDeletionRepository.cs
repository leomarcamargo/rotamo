using Rotamo.Accounts.Domain.Entities;

namespace Rotamo.Accounts.Domain.Abstractions;

/// <summary>Stores the files that are waiting to be deleted in the Files service.</summary>
public interface IFileDeletionRepository
{
    /// <summary>Queues a file. It is saved with the next save of the account, in the same transaction.</summary>
    /// <param name="fileDeletion">The entry to add.</param>
    void Add(FileDeletion fileDeletion);

    /// <summary>Lists the oldest entries that are still waiting.</summary>
    /// <param name="take">How many entries to return at most.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The entries, the oldest first, none when nothing is waiting.</returns>
    Task<IReadOnlyList<FileDeletion>> ListPendingAsync(
        int take,
        CancellationToken cancellationToken);

    /// <summary>Removes an entry once Files deleted the file. An entry that is already gone is not an error.</summary>
    /// <param name="fileId">The file.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes when the entry is gone.</returns>
    Task RemoveAsync(
        Guid fileId,
        CancellationToken cancellationToken);
}
