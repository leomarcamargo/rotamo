using Rotamo.Domain.Core.Exceptions;
using Rotamo.Infrastructure.Core.Storages;

namespace Rotamo.Files.Application.Services.Abstractions;

/// <summary>Stores the content of the files in the blob container of their folder.</summary>
public interface IFileBlobService
{
    /// <summary>Stores the content of a file.</summary>
    /// <param name="folder">The folder, which is also the container.</param>
    /// <param name="blobName">The blob name.</param>
    /// <param name="content">The content, positioned at its start.</param>
    /// <param name="contentType">The media type.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes when the content is stored.</returns>
    /// <exception cref="DependencyUnavailableException">The storage did not answer.</exception>
    Task UploadAsync(
        string folder,
        string blobName,
        Stream content,
        string contentType,
        CancellationToken cancellationToken);

    /// <summary>Deletes a blob. A blob that is already gone is not an error.</summary>
    /// <param name="folder">The folder, which is also the container.</param>
    /// <param name="blobName">The blob name.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><see langword="true"/> when the blob existed.</returns>
    /// <exception cref="DependencyUnavailableException">The storage did not answer.</exception>
    Task<bool> DeleteAsync(
        string folder,
        string blobName,
        CancellationToken cancellationToken);

    /// <summary>Lists the blobs of a folder.</summary>
    /// <param name="folder">The folder, which is also the container.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The blobs, none when the container does not exist yet.</returns>
    Task<IReadOnlyList<StoredObject>> ListAsync(
        string folder,
        CancellationToken cancellationToken);

    /// <summary>Creates a short-lived signed URL to read one blob, with the address that clients use.</summary>
    /// <param name="folder">The folder, which is also the container.</param>
    /// <param name="blobName">The blob name.</param>
    /// <returns>The URL.</returns>
    Uri CreateReadUrl(
        string folder,
        string blobName);
}
