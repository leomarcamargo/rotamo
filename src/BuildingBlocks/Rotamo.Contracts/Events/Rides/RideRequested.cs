using Rotamo.Contracts.Topologies;

namespace Rotamo.Contracts.Events.Rides;

/// <summary>An account asked for a ride; the ride is pending until the vehicle is unlocked.</summary>
/// <param name="RideId">The ride.</param>
/// <param name="AccountId">The account who rides.</param>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="RequestedAt">When the ride was requested.</param>
public sealed record RideRequested(
    Guid RideId,
    Guid AccountId,
    Guid VehicleId,
    DateTimeOffset RequestedAt) : IIntegrationEvent
{
    /// <inheritdoc />
    public static string Exchange => ExchangeNames.Rides;

    /// <inheritdoc />
    public static string Type => "ride.requested.v1";
}
