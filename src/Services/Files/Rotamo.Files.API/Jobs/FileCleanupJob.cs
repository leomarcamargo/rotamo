using Microsoft.Extensions.Options;
using Rotamo.Files.Application.Options;
using Rotamo.Files.Application.Services.Abstractions;

namespace Rotamo.Files.API.Jobs;

/// <summary>
/// Deletes the uploads that nobody confirmed and the blobs that have no record: once shortly after the service starts,
/// so a service that restarts often still cleans, and then at a fixed interval. Several instances may run at once:
/// deleting a blob that is already gone is harmless.
/// </summary>
/// <param name="serviceScopeFactory">Creates a scope for each run.</param>
/// <param name="filesOptions">How often to run.</param>
/// <param name="timeProvider">The clock.</param>
/// <param name="logger">The logger.</param>
internal sealed partial class FileCleanupJob(
    IServiceScopeFactory serviceScopeFactory,
    IOptions<FilesOptions> filesOptions,
    TimeProvider timeProvider,
    ILogger<FileCleanupJob> logger)
    : BackgroundService
{
    private static readonly TimeSpan _startupDelay = TimeSpan.FromMinutes(1);

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(_startupDelay, timeProvider, stoppingToken);
        await CleanAsync(stoppingToken);

        using var periodicTimer = new PeriodicTimer(filesOptions.Value.CleanupInterval, timeProvider);

        while (await periodicTimer.WaitForNextTickAsync(stoppingToken))
        {
            await CleanAsync(stoppingToken);
        }
    }

    private async Task CleanAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = serviceScopeFactory.CreateAsyncScope();
            var fileCleaner = scope.ServiceProvider.GetRequiredService<IFileCleaner>();
            await fileCleaner.CleanAsync(stoppingToken);
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            // A failed run must not stop the service; the next one tries again.
            LogRunFailed(exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not clean the stored files")]
    private partial void LogRunFailed(Exception exception);
}
