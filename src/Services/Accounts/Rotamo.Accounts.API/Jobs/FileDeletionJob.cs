using Microsoft.Extensions.Options;
using Rotamo.Accounts.Application.Options;
using Rotamo.Accounts.Application.Services.Abstractions;

namespace Rotamo.Accounts.API.Jobs;

/// <summary>
/// Deletes in Files the files that no account points at any more and whose first delete failed: once shortly after the
/// service starts, so a service that restarts often still retries, and then at a fixed interval. Several instances may
/// run at once: deleting a file that is already gone is harmless.
/// </summary>
/// <param name="serviceScopeFactory">Creates a scope for each run.</param>
/// <param name="fileDeletionOptions">How often to run.</param>
/// <param name="timeProvider">The clock.</param>
/// <param name="logger">The logger.</param>
internal sealed partial class FileDeletionJob(
    IServiceScopeFactory serviceScopeFactory,
    IOptions<FileDeletionOptions> fileDeletionOptions,
    TimeProvider timeProvider,
    ILogger<FileDeletionJob> logger)
    : BackgroundService
{
    private static readonly TimeSpan _startupDelay = TimeSpan.FromMinutes(1);

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(_startupDelay, timeProvider, stoppingToken);
        await DeleteAsync(stoppingToken);

        using var periodicTimer = new PeriodicTimer(fileDeletionOptions.Value.RetryInterval, timeProvider);

        while (await periodicTimer.WaitForNextTickAsync(stoppingToken))
        {
            await DeleteAsync(stoppingToken);
        }
    }

    private async Task DeleteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = serviceScopeFactory.CreateAsyncScope();
            var fileDeletionService = scope.ServiceProvider.GetRequiredService<IFileDeletionService>();
            await fileDeletionService.DeletePendingAsync(stoppingToken);
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            // A failed run must not stop the service; the next one tries again.
            LogRunFailed(exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not delete the files that wait in the queue")]
    private partial void LogRunFailed(Exception exception);
}
