using Microsoft.Extensions.Options;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Files.Application.Options;
using Rotamo.Files.Application.Services.Abstractions;
using Rotamo.Infrastructure.Core.Storages;

namespace Rotamo.Files.Application.Services;

/// <summary>The <see cref="IFileBlobService"/> over <see cref="IStorageProvider"/>.</summary>
/// <param name="storageProvider">The blob storage.</param>
/// <param name="filesOptions">The settings.</param>
public sealed class FileBlobService(
    IStorageProvider storageProvider,
    IOptions<FilesOptions> filesOptions) : IFileBlobService
{
    private readonly FilesOptions _filesOptions = filesOptions.Value;

    /// <inheritdoc />
    public async Task UploadAsync(
        string folder,
        string blobName,
        Stream content,
        string contentType,
        CancellationToken cancellationToken)
    {
        try
        {
            await storageProvider.UploadAsync(folder, blobName, content, contentType, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new DependencyUnavailableException("The file storage did not answer", exception);
        }
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(
        string folder,
        string blobName,
        CancellationToken cancellationToken)
    {
        try
        {
            return await storageProvider.DeleteAsync(folder, blobName, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new DependencyUnavailableException("The file storage did not answer", exception);
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<StoredObject>> ListAsync(
        string folder,
        CancellationToken cancellationToken) =>
        storageProvider.ListAsync(folder, cancellationToken);

    /// <inheritdoc />
    public Uri CreateReadUrl(
        string folder,
        string blobName)
    {
        var url = storageProvider.CreateSignedUrl(folder, blobName, StorageAccess.Read, _filesOptions.UrlValidity);

        if (_filesOptions.PublicBlobEndpoint is null)
            return url;

        // The signature covers the path and the query, not the host, so the public address can replace the internal one.
        return new UriBuilder(url)
        {
            Scheme = _filesOptions.PublicBlobEndpoint.Scheme,
            Host = _filesOptions.PublicBlobEndpoint.Host,
            Port = _filesOptions.PublicBlobEndpoint.Port,
        }.Uri;
    }
}
