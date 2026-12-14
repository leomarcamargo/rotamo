using Rotamo.Contracts.Topologies;

namespace Rotamo.Contracts.Events.Rides;

/// <summary>The ride was cancelled before it started.</summary>
/// <param name="RideId">The ride.</param>
/// <param name="AccountId">The account who rides.</param>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="CancelledAt">When the ride was cancelled.</param>
public sealed record RideCancelled(
    Guid RideId,
    Guid AccountId,
    Guid VehicleId,
    DateTimeOffset CancelledAt) : IIntegrationEvent
{
    /// <inheritdoc />
    public static string Exchange => ExchangeNames.Rides;

    /// <inheritdoc />
    public static string Type => "ride.cancelled.v1";
}
