using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Rotamo.Infrastructure.Core.Storages;

namespace Rotamo.Infrastructure.CrossCutting.StorageAccount.Providers;

/// <summary>
/// An <see cref="IStorageProvider"/> over Azure Blob Storage (Azurite locally). Containers are created on first use
/// and stay private.
/// </summary>
/// <param name="blobServiceClient">The blob service client, normally registered by the Aspire integration.</param>
/// <param name="timeProvider">The clock used to compute the SAS expiry.</param>
public sealed class AzureBlobStorageProvider(
    BlobServiceClient blobServiceClient,
    TimeProvider timeProvider) : IStorageProvider
{
    /// <inheritdoc />
    public async Task UploadAsync(
        string container,
        string name,
        Stream content,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        var blobContainerClient = blobServiceClient.GetBlobContainerClient(container);
        await blobContainerClient.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);

        var blobUploadOptions = new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = contentType } };
        await blobContainerClient.GetBlobClient(name).UploadAsync(content, blobUploadOptions, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Stream?> DownloadAsync(
        string container,
        string name,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await blobServiceClient.GetBlobContainerClient(container).GetBlobClient(name)
                .OpenReadAsync(cancellationToken: cancellationToken);
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(
        string container,
        string name,
        CancellationToken cancellationToken = default)
    {
        var response = await blobServiceClient.GetBlobContainerClient(container).GetBlobClient(name)
            .DeleteIfExistsAsync(cancellationToken: cancellationToken);
        return response.Value;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<StoredObject>> ListAsync(
        string container,
        CancellationToken cancellationToken = default)
    {
        var objects = new List<StoredObject>();
        var blobContainerClient = blobServiceClient.GetBlobContainerClient(container);

        try
        {
            await foreach (var blob in blobContainerClient.GetBlobsAsync(cancellationToken: cancellationToken))
            {
                objects.Add(new StoredObject(blob.Name, blob.Properties.CreatedOn ?? DateTimeOffset.MinValue));
            }
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            return [];
        }

        return objects;
    }

    /// <inheritdoc />
    public Uri CreateSignedUrl(
        string container,
        string name,
        StorageAccess access,
        TimeSpan validity)
    {
        if (validity <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(validity), validity, "The validity must be positive.");

        var blobClient = blobServiceClient.GetBlobContainerClient(container).GetBlobClient(name);
        var permissions = access == StorageAccess.Read ? BlobSasPermissions.Read : BlobSasPermissions.Create | BlobSasPermissions.Write;

        return blobClient.GenerateSasUri(permissions, timeProvider.GetUtcNow().Add(validity));
    }
}
