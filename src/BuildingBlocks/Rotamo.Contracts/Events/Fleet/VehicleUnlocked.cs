using Rotamo.Contracts.Topologies;

namespace Rotamo.Contracts.Events.Fleet;

/// <summary>The vehicle was unlocked for a ride.</summary>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="RideId">The ride.</param>
/// <param name="UnlockedAt">When the vehicle was unlocked.</param>
public sealed record VehicleUnlocked(
    Guid VehicleId,
    Guid RideId,
    DateTimeOffset UnlockedAt) : IIntegrationEvent
{
    /// <inheritdoc />
    public static string Exchange => ExchangeNames.Fleet;

    /// <inheritdoc />
    public static string Type => "vehicle.unlocked.v1";
}
