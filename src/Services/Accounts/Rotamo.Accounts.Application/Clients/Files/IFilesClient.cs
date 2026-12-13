using FluentValidation;
using Rotamo.Accounts.Application.Clients.Files.Models;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Clients.Files;

/// <summary>The calls Accounts makes to the Files service.</summary>
public interface IFilesClient
{
    /// <summary>Stores a file in a folder. It stays pending until it is confirmed.</summary>
    /// <param name="folder">The folder, which Files checks against its policy.</param>
    /// <param name="ownerId">The account that owns the file.</param>
    /// <param name="fileName">The name the person gave the file.</param>
    /// <param name="content">The content, positioned at its start.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The stored file.</returns>
    /// <exception cref="ValidationException">Files refused the file, for instance because of its format or size.</exception>
    /// <exception cref="DependencyUnavailableException">Files did not answer properly.</exception>
    Task<FileResponse> UploadAsync(
        string folder,
        Guid ownerId,
        string fileName,
        Stream content,
        CancellationToken cancellationToken);

    /// <summary>Confirms a pending file, so it is not deleted when its time runs out.</summary>
    /// <param name="fileId">The file.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes when the file is confirmed.</returns>
    /// <exception cref="DependencyUnavailableException">Files did not answer properly.</exception>
    Task ConfirmAsync(
        Guid fileId,
        CancellationToken cancellationToken);

    /// <summary>Deletes a file. A file that Files does not know is already deleted.</summary>
    /// <param name="fileId">The file.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes when the file is gone.</returns>
    /// <exception cref="DependencyUnavailableException">Files did not answer properly.</exception>
    Task DeleteAsync(
        Guid fileId,
        CancellationToken cancellationToken);

    /// <summary>Deletes everything an owner has in a folder.</summary>
    /// <param name="ownerId">The owner.</param>
    /// <param name="folder">The folder.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes when the files are gone.</returns>
    /// <exception cref="DependencyUnavailableException">Files did not answer properly.</exception>
    Task DeleteByOwnerAsync(
        Guid ownerId,
        string folder,
        CancellationToken cancellationToken);

    /// <summary>Asks for the signed read URLs of several files in one call. Files that do not exist are left out.</summary>
    /// <param name="fileIds">The files.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The URL of each file that was found, by file.</returns>
    /// <exception cref="DependencyUnavailableException">Files did not answer properly.</exception>
    Task<IReadOnlyDictionary<Guid, Uri>> GetUrlsAsync(
        IReadOnlyCollection<Guid> fileIds,
        CancellationToken cancellationToken);
}
