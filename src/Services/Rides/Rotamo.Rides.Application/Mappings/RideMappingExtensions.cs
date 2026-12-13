using Rotamo.Rides.Application.Dtos;
using Rotamo.Rides.Domain.Entities;

namespace Rotamo.Rides.Application.Mappings;

/// <summary>Maps rides to what the use cases return.</summary>
internal static class RideMappingExtensions
{
    /// <summary>Maps a ride.</summary>
    /// <param name="ride">The ride.</param>
    /// <returns>The DTO.</returns>
    public static RideDto ToDto(this Ride ride) =>
        new(
            ride.Id,
            ride.VehicleId,
            ride.AccountId,
            ride.Status,
            ride.StartedAt,
            ride.FinishedAt,
            ride.OdometerKm,
            ride.EnergyPercent,
            ride.FailureReason);
}
