using Microsoft.Extensions.Options;
using Rotamo.Rides.Application.Options;
using Rotamo.Rides.Application.Services.Abstractions;

namespace Rotamo.Rides.Worker.Jobs;

/// <summary>
/// Fails the rides that stayed pending longer than the timeout, at a fixed interval. Several workers may run at once:
/// the version of each ride lets only one of them fail it.
/// </summary>
/// <param name="serviceScopeFactory">Creates a scope for each run.</param>
/// <param name="pendingRideOptions">How often to run.</param>
/// <param name="timeProvider">The clock.</param>
/// <param name="logger">The logger.</param>
internal sealed partial class PendingRideTimeoutJob(
    IServiceScopeFactory serviceScopeFactory,
    IOptions<PendingRideOptions> pendingRideOptions,
    TimeProvider timeProvider,
    ILogger<PendingRideTimeoutJob> logger)
    : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var periodicTimer = new PeriodicTimer(pendingRideOptions.Value.SweepInterval, timeProvider);

        while (await periodicTimer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = serviceScopeFactory.CreateAsyncScope();
                var pendingRideService = scope.ServiceProvider.GetRequiredService<IPendingRideService>();
                var failed = await pendingRideService.FailStaleAsync(stoppingToken);

                if (failed > 0)
                    LogFailed(failed);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                // A failed run must not stop the worker; the next one tries again.
                LogRunFailed(exception);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed {Count} rides that stayed pending too long")]
    private partial void LogFailed(int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not fail the stale pending rides")]
    private partial void LogRunFailed(Exception exception);
}
