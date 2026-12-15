namespace Rotamo.Rides.Application.Services.Abstractions;

/// <summary>
/// Moves a pending ride out of that state, when Fleet answers the request of the vehicle or the answer does not come.
/// It is called by the worker of Rides, never by the API (ADR 0032).
/// </summary>
public interface IPendingRideService
{
    /// <summary>
    /// Starts a pending ride because Fleet unlocked its vehicle. A repeated message, or a ride that is missing or no longer
    /// pending (it failed by timeout or was cancelled meanwhile), changes nothing.
    /// </summary>
    /// <param name="messageId">The identifier of the <c>VehicleUnlocked</c> message, kept by the inbox.</param>
    /// <param name="rideId">The ride whose vehicle was unlocked.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>A task that completes when the ride and its event are saved.</returns>
    Task StartAsync(
        Guid messageId,
        Guid rideId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Fails a pending ride because Fleet could not unlock its vehicle, and publishes <c>RideFailed</c> in the same
    /// transaction. A repeated message, or a ride that is no longer pending, changes nothing.
    /// </summary>
    /// <param name="messageId">The identifier of the <c>VehicleUnlockFailed</c> message, kept by the inbox.</param>
    /// <param name="rideId">The ride whose vehicle could not be unlocked.</param>
    /// <param name="reason">Why the vehicle could not be unlocked.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>A task that completes when the ride and its event are saved.</returns>
    Task FailAsync(
        Guid messageId,
        Guid rideId,
        string reason,
        CancellationToken cancellationToken);

    /// <summary>
    /// Fails the rides that stayed pending longer than the timeout. Every ride is saved on its own with its
    /// <c>RideFailed</c> event, so a conflict with a late unlock leaves only that ride for the next run.
    /// </summary>
    /// <param name="cancellationToken">Cancels the run.</param>
    /// <returns>How many rides failed.</returns>
    Task<int> FailStaleAsync(CancellationToken cancellationToken);
}
