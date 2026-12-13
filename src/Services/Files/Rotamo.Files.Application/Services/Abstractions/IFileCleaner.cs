using Rotamo.Files.Application.Models;

namespace Rotamo.Files.Application.Services.Abstractions;

/// <summary>Removes what no one will ever use: uploads nobody confirmed and blobs that have no record.</summary>
public interface IFileCleaner
{
    /// <summary>Runs one cleanup.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>What was removed.</returns>
    Task<CleanupResult> CleanAsync(CancellationToken cancellationToken);
}
