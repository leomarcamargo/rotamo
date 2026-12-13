namespace Rotamo.Accounts.Application.Services.Abstractions;

/// <summary>Deletes the photo blobs that no account points at.</summary>
public interface IOrphanPhotoCleaner
{
    /// <summary>Deletes the orphan blobs older than the grace period.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>How many blobs were deleted.</returns>
    Task<int> CleanAsync(CancellationToken cancellationToken);
}
