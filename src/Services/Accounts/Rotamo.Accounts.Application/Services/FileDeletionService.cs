using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Rotamo.Accounts.Application.Clients.Files;
using Rotamo.Accounts.Application.Options;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Services;

/// <summary>The <see cref="IFileDeletionService"/> over <see cref="IFilesClient"/> and the queue of the database.</summary>
/// <param name="fileDeletionRepository">The files that wait to be deleted.</param>
/// <param name="filesClient">The client of the Files service.</param>
/// <param name="fileDeletionOptions">The size of a run.</param>
/// <param name="logger">The logger.</param>
public sealed partial class FileDeletionService(
    IFileDeletionRepository fileDeletionRepository,
    IFilesClient filesClient,
    IOptions<FileDeletionOptions> fileDeletionOptions,
    ILogger<FileDeletionService> logger) : IFileDeletionService
{
    /// <inheritdoc />
    public async Task<int> DeletePendingAsync(CancellationToken cancellationToken)
    {
        var pending = await fileDeletionRepository.ListPendingAsync(fileDeletionOptions.Value.BatchSize, cancellationToken);
        var deleted = 0;

        foreach (var fileDeletion in pending)
        {
            try
            {
                // Deleting a file that Files no longer has is a success, so a repeated run is harmless.
                await filesClient.DeleteAsync(fileDeletion.FileId, cancellationToken);
            }
            catch (DependencyUnavailableException exception)
            {
                // Files is down: the next files would fail too, so the rest waits for the next run.
                LogStopped(exception, pending.Count - deleted);
                break;
            }

            await fileDeletionRepository.RemoveAsync(fileDeletion.FileId, cancellationToken);
            deleted++;
        }

        return deleted;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The Files service did not answer; {Waiting} file(s) wait for the next run")]
    private partial void LogStopped(
        Exception exception,
        int waiting);
}
