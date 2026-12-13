using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Files.Application.Models;
using Rotamo.Files.Application.Options;
using Rotamo.Files.Application.Services.Abstractions;
using Rotamo.Files.Domain.Abstractions;

namespace Rotamo.Files.Application.Services;

/// <summary>
/// Deletes the pending files whose time to be confirmed is over, and the blobs that no record points at. A blob counts
/// as an orphan when it is older than the grace period, so an upload that is still being saved is safe.
/// </summary>
/// <param name="storedFileRepository">The file repository.</param>
/// <param name="fileBlobService">The blob storage.</param>
/// <param name="folderPolicyService">Lists the folders.</param>
/// <param name="filesOptions">The settings.</param>
/// <param name="timeProvider">The clock.</param>
/// <param name="logger">The logger.</param>
public sealed partial class FileCleaner(
    IStoredFileRepository storedFileRepository,
    IFileBlobService fileBlobService,
    IFolderPolicyService folderPolicyService,
    IOptions<FilesOptions> filesOptions,
    TimeProvider timeProvider,
    ILogger<FileCleaner> logger) : IFileCleaner
{
    private const int BatchSize = 100;

    private readonly FilesOptions _filesOptions = filesOptions.Value;

    /// <inheritdoc />
    public async Task<CleanupResult> CleanAsync(CancellationToken cancellationToken)
    {
        var expired = await DeleteExpiredAsync(cancellationToken);
        var orphans = await DeleteOrphanBlobsAsync(cancellationToken);

        if (expired > 0 || orphans > 0)
            LogCleaned(logger, expired, orphans);

        return new CleanupResult(expired, orphans);
    }

    private async Task<int> DeleteExpiredAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var deleted = 0;

        while (true)
        {
            var storedFiles = await storedFileRepository.ListExpiredAsync(now, BatchSize, cancellationToken);
            var progress = 0;

            foreach (var storedFile in storedFiles)
            {
                try
                {
                    await fileBlobService.DeleteAsync(storedFile.Folder, storedFile.BlobName, cancellationToken);
                    storedFile.MarkDeleted(now);
                    progress++;
                }
                catch (DependencyUnavailableException exception)
                {
                    // The record stays pending and expired, so the next run tries again.
                    LogDeleteFailed(logger, exception, storedFile.Id);
                }
            }

            await storedFileRepository.SaveChangesAsync(cancellationToken);
            deleted += progress;

            if (progress == 0 || storedFiles.Count < BatchSize)
                return deleted;
        }
    }

    private async Task<int> DeleteOrphanBlobsAsync(CancellationToken cancellationToken)
    {
        var limit = timeProvider.GetUtcNow() - _filesOptions.OrphanGracePeriod;
        var deleted = 0;

        foreach (var folder in folderPolicyService.ListFolders())
        {
            // The blobs are listed before the records are read, so a file stored between the two reads is newer than
            // the listing and is never seen as an orphan.
            var blobs = await fileBlobService.ListAsync(folder, cancellationToken);
            var known = await storedFileRepository.ListBlobNamesAsync(folder, cancellationToken);

            foreach (var blob in blobs.Where(blob => !known.Contains(blob.Name) && blob.CreatedAt < limit))
            {
                var wasDeleted = await fileBlobService.DeleteAsync(folder, blob.Name, cancellationToken);

                if (wasDeleted)
                    deleted++;
            }
        }

        return deleted;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Deleted {Expired} unconfirmed files and {Orphans} orphan blobs.")]
    private static partial void LogCleaned(
        ILogger logger,
        int expired,
        int orphans);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The blob of the expired file {FileId} could not be deleted; the next run tries again.")]
    private static partial void LogDeleteFailed(
        ILogger logger,
        Exception exception,
        Guid fileId);
}
