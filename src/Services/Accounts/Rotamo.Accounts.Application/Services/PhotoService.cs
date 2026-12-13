using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Rotamo.Accounts.Application.Models;
using Rotamo.Accounts.Application.Options;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Infrastructure.Core.Storages;

namespace Rotamo.Accounts.Application.Services;

/// <summary>The <see cref="IPhotoService"/> over <see cref="IStorageProvider"/>.</summary>
/// <param name="storageProvider">The blob storage.</param>
/// <param name="photoOptions">The photo settings.</param>
/// <param name="logger">The logger.</param>
public sealed partial class PhotoService(
    IStorageProvider storageProvider,
    IOptions<PhotoOptions> photoOptions,
    ILogger<PhotoService> logger) : IPhotoService
{
    private readonly PhotoOptions _options = photoOptions.Value;

    /// <inheritdoc />
    public async Task<StoredPhoto> StoreAsync(
        Guid accountId,
        Stream content,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);

        var header = new byte[ImageFormatDetector.HeaderLength];
        var read = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        var format = ImageFormatDetector.Detect(header.AsSpan(0, read));

        if (format is null)
            throw new ValidationException([new ValidationFailure("photo", "The photo must be a JPEG, PNG or WebP image")]);

        // The header was read from the stream, so the upload starts again from the beginning.
        content.Seek(0, SeekOrigin.Begin);

        var version = Guid.CreateVersion7();
        var blobName = Account.BlobNameOf(accountId, version, format.Extension);
        await storageProvider.UploadAsync(_options.Container, blobName, content, format.ContentType, cancellationToken);

        return new StoredPhoto(version, format.Extension, blobName);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(
        string? blobName,
        CancellationToken cancellationToken)
    {
        if (blobName is null)
            return;

        try
        {
            await storageProvider.DeleteAsync(_options.Container, blobName, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogDeleteFailed(logger, exception, blobName);
        }
    }

    /// <inheritdoc />
    public Uri? CreateUrl(string? blobName)
    {
        if (blobName is null)
            return null;

        var url = storageProvider.CreateSignedUrl(_options.Container, blobName, StorageAccess.Read, _options.UrlValidity);

        if (_options.PublicBlobEndpoint is null)
            return url;

        // The signature covers the path and the query, not the host, so the public address can replace the internal one.
        return new UriBuilder(url)
        {
            Scheme = _options.PublicBlobEndpoint.Scheme,
            Host = _options.PublicBlobEndpoint.Host,
            Port = _options.PublicBlobEndpoint.Port,
        }.Uri;
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The photo blob {BlobName} could not be deleted; the orphan cleanup will remove it.")]
    private static partial void LogDeleteFailed(
        ILogger logger,
        Exception exception,
        string blobName);
}
