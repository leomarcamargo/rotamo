using Rotamo.Contracts.Topologies;

namespace Rotamo.Contracts.Events.Rides;

/// <summary>The ride ended with the final state of the vehicle.</summary>
/// <param name="RideId">The ride.</param>
/// <param name="AccountId">The account who rides.</param>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="StartedAt">When the ride started.</param>
/// <param name="FinishedAt">When the ride finished.</param>
/// <param name="OdometerKm">The odometer of the vehicle in kilometers at the end.</param>
/// <param name="EnergyPercent">The battery or fuel level from 0 to 100 at the end.</param>
public sealed record RideFinished(
    Guid RideId,
    Guid AccountId,
    Guid VehicleId,
    DateTimeOffset StartedAt,
    DateTimeOffset FinishedAt,
    decimal OdometerKm,
    int EnergyPercent) : IIntegrationEvent
{
    /// <inheritdoc />
    public static string Exchange => ExchangeNames.Rides;

    /// <inheritdoc />
    public static string Type => "ride.finished.v1";
}
