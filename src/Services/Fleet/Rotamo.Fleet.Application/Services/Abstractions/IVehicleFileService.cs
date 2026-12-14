namespace Rotamo.Fleet.Application.Services.Abstractions;

/// <summary>
/// What the use cases do with the photos of vehicles that must not fail the request: reading the signed URLs, where a
/// photo that cannot be shown is left out, and deleting a photo that no vehicle points at any more.
/// </summary>
public interface IVehicleFileService
{
    /// <summary>Gets the signed read URLs of several photos in one call to Files.</summary>
    /// <param name="fileIds">The files. Entries without a file are ignored.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The URL of each file that could be shown, by file. It is empty when Files does not answer.</returns>
    Task<IReadOnlyDictionary<Guid, Uri>> GetUrlsAsync(
        IEnumerable<Guid?> fileIds,
        CancellationToken cancellationToken);

    /// <summary>Gets the signed read URL of one photo.</summary>
    /// <param name="fileId">The file, or <see langword="null"/> when there is nothing to show.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The URL, or <see langword="null"/> when there is no photo or it cannot be shown now.</returns>
    Task<Uri?> GetUrlAsync(
        Guid? fileId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Deletes a photo that no vehicle points at any more. A failure is logged and not thrown: the request has done
    /// what it was asked.
    /// </summary>
    /// <param name="fileId">The file, or <see langword="null"/> when there is nothing to delete.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes when Files answered or the failure was logged.</returns>
    Task TryDeleteAsync(
        Guid? fileId,
        CancellationToken cancellationToken);
}
