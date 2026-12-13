namespace Rotamo.Accounts.Application.Services.Abstractions;

/// <summary>
/// What the use cases do with the files of an account that must not fail the request: reading the signed URLs, where a
/// file that cannot be shown is just left out, and deleting a file that is already unreferenced.
/// </summary>
public interface IAccountFileService
{
    /// <summary>Gets the signed read URL of a file. When Files does not answer, there is no URL and the request goes on.</summary>
    /// <param name="fileId">The file, or <see langword="null"/> when there is nothing to show.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The URL, or <see langword="null"/> when there is no file or it cannot be shown now.</returns>
    Task<Uri?> GetUrlAsync(
        Guid? fileId,
        CancellationToken cancellationToken);

    /// <summary>Gets the signed read URLs of several files in one call to Files.</summary>
    /// <param name="fileIds">The files. Entries without a file are ignored.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The URL of each file that could be shown, by file. It is empty when Files does not answer.</returns>
    Task<IReadOnlyDictionary<Guid, Uri>> GetUrlsAsync(
        IEnumerable<Guid?> fileIds,
        CancellationToken cancellationToken);

    /// <summary>
    /// Deletes a file that no account points at any more. A failure is logged and not thrown: the request has done what
    /// it was asked. The caller decides whether a file that stayed behind is queued for a retry.
    /// </summary>
    /// <param name="fileId">The file, or <see langword="null"/> when there is nothing to delete.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><see langword="true"/> when Files deleted the file or there was nothing to delete.</returns>
    Task<bool> TryDeleteAsync(
        Guid? fileId,
        CancellationToken cancellationToken);
}
