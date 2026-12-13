using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Rotamo.Accounts.Application.Options;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Infrastructure.Core.Storages;

namespace Rotamo.Accounts.Application.Services;

/// <summary>
/// Removes the photo blobs left behind when an upload was stored but the account was never updated, or when a delete
/// failed. A blob counts as an orphan when no account points at it and it is older than the grace period, so an upload
/// that is still being saved is safe.
/// </summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="storageProvider">The blob storage.</param>
/// <param name="photoOptions">The photo settings.</param>
/// <param name="timeProvider">The clock.</param>
/// <param name="logger">The logger.</param>
public sealed partial class OrphanPhotoCleaner(
    IAccountRepository accountRepository,
    IStorageProvider storageProvider,
    IOptions<PhotoOptions> photoOptions,
    TimeProvider timeProvider,
    ILogger<OrphanPhotoCleaner> logger) : IOrphanPhotoCleaner
{
    private readonly PhotoOptions _options = photoOptions.Value;

    /// <inheritdoc />
    public async Task<int> CleanAsync(CancellationToken cancellationToken)
    {
        // The blobs are listed before the accounts are read, so a photo stored between the two reads is newer than
        // the listing and is never seen as an orphan.
        var blobs = await storageProvider.ListAsync(_options.Container, cancellationToken);
        var referenced = await accountRepository.ListPhotoBlobNamesAsync(cancellationToken);
        var limit = timeProvider.GetUtcNow() - _options.OrphanGracePeriod;

        var deleted = 0;

        foreach (var blob in blobs)
        {
            var isOrphan = !referenced.Contains(blob.Name) && blob.CreatedAt < limit;
            if (!isOrphan)
                continue;

            var wasDeleted = await storageProvider.DeleteAsync(_options.Container, blob.Name, cancellationToken);
            if (wasDeleted)
                deleted++;
        }

        if (deleted > 0)
            LogCleaned(logger, deleted);

        return deleted;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Deleted {Count} orphan profile photo blobs.")]
    private static partial void LogCleaned(
        ILogger logger,
        int count);
}
