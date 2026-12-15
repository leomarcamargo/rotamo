using Rotamo.Domain.Core.Exceptions;
using Rotamo.Rides.Application.Clients.Fleet.Models;

namespace Rotamo.Rides.Application.Clients.Fleet;

/// <summary>The calls Rides makes to the Fleet service.</summary>
public interface IFleetClient
{
    /// <summary>Reads the latest telemetry of a vehicle.</summary>
    /// <param name="vehicleId">The vehicle identifier.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The reading.</returns>
    /// <exception cref="EntityNotFoundException">The vehicle does not exist.</exception>
    Task<VehicleTelemetry> GetLatestTelemetryAsync(
        Guid vehicleId,
        CancellationToken cancellationToken);

    /// <summary>Reserves a vehicle for a ride. Repeating the call for the same ride returns the same reservation.</summary>
    /// <param name="vehicleId">The vehicle identifier.</param>
    /// <param name="rideId">The ride that holds the vehicle, used as the idempotency key.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes when the vehicle is reserved.</returns>
    /// <exception cref="EntityNotFoundException">The vehicle does not exist.</exception>
    /// <exception cref="BusinessException">Fleet refused the reservation.</exception>
    Task ReserveVehicleAsync(
        Guid vehicleId,
        Guid rideId,
        CancellationToken cancellationToken);

    /// <summary>Releases the vehicle held by a ride. A vehicle or reservation that is gone counts as released.</summary>
    /// <param name="vehicleId">The vehicle identifier.</param>
    /// <param name="rideId">The ride that holds the vehicle.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes when the vehicle is released.</returns>
    Task ReleaseReservationAsync(
        Guid vehicleId,
        Guid rideId,
        CancellationToken cancellationToken);
}
