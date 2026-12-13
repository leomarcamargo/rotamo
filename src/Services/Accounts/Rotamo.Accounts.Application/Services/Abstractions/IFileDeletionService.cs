namespace Rotamo.Accounts.Application.Services.Abstractions;

/// <summary>Deletes, in the Files service, the files that no account points at any more.</summary>
public interface IFileDeletionService
{
    /// <summary>
    /// Tries to delete the files that are waiting, the oldest first. A file that Files has deleted leaves the queue; when
    /// Files does not answer the run stops and the rest waits for the next one.
    /// </summary>
    /// <param name="cancellationToken">Cancels the run.</param>
    /// <returns>How many files were deleted.</returns>
    Task<int> DeletePendingAsync(CancellationToken cancellationToken);
}
