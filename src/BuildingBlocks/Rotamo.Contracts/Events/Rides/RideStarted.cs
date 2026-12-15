using Rotamo.Contracts.Topologies;

namespace Rotamo.Contracts.Events.Rides;

/// <summary>The vehicle was unlocked and the ride is in progress.</summary>
/// <param name="RideId">The ride.</param>
/// <param name="AccountId">The account who rides.</param>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="StartedAt">When the ride started.</param>
public sealed record RideStarted(
    Guid RideId,
    Guid AccountId,
    Guid VehicleId,
    DateTimeOffset StartedAt) : IIntegrationEvent
{
    /// <inheritdoc />
    public static string Exchange => ExchangeNames.Rides;

    /// <inheritdoc />
    public static string Type => "ride.started.v1";
}
