namespace Rotamo.Fleet.Application.Services.Abstractions;

/// <summary>
/// Acts on the vehicle of a ride when Rides says something about the ride. It is called by the worker of Fleet, never by
/// the API (ADR 0032). Every method drops a message that was already handled, or that is older than the last one applied
/// to the reservation of the ride.
/// </summary>
public interface IRideVehicleService
{
    /// <summary>
    /// Unlocks the vehicle reserved for a requested ride. The reservation becomes confirmed and the vehicle goes in a
    /// ride, and <c>VehicleUnlocked</c> is saved with them. When the vehicle cannot be unlocked, <c>VehicleUnlockFailed</c>
    /// is saved instead and the reservation stays until the ride is failed.
    /// </summary>
    /// <param name="messageId">The identifier of the <c>RideRequested</c> message, kept by the inbox.</param>
    /// <param name="rideVersion">The aggregate version of the ride in the envelope of the message.</param>
    /// <param name="rideId">The ride.</param>
    /// <param name="vehicleId">The vehicle reserved for the ride.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>A task that completes when the change and its event are saved.</returns>
    Task UnlockAsync(
        Guid messageId,
        long rideVersion,
        Guid rideId,
        Guid vehicleId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Locks the vehicle of a ride that finished, failed or was cancelled, and makes it available again. If the telematics
    /// refuses to lock it, the call throws and the vehicle stays held, so the message is retried.
    /// </summary>
    /// <param name="messageId">The identifier of the message, kept by the inbox.</param>
    /// <param name="rideVersion">The aggregate version of the ride in the envelope of the message.</param>
    /// <param name="rideId">The ride that ended.</param>
    /// <param name="vehicleId">The vehicle of the ride.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>A task that completes when the vehicle is released.</returns>
    Task ReleaseAsync(
        Guid messageId,
        long rideVersion,
        Guid rideId,
        Guid vehicleId,
        CancellationToken cancellationToken);
}
