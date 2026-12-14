using Rotamo.Contracts.Topologies;

namespace Rotamo.Contracts.Events.Rides;

/// <summary>The ride could not start or timed out while pending.</summary>
/// <param name="RideId">The ride.</param>
/// <param name="AccountId">The account who rides.</param>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="Reason">Why it failed.</param>
/// <param name="FailedAt">When it failed.</param>
public sealed record RideFailed(
    Guid RideId,
    Guid AccountId,
    Guid VehicleId,
    string Reason,
    DateTimeOffset FailedAt) : IIntegrationEvent
{
    /// <inheritdoc />
    public static string Exchange => ExchangeNames.Rides;

    /// <inheritdoc />
    public static string Type => "ride.failed.v1";
}
