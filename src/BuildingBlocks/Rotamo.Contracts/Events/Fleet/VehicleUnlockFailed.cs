using Rotamo.Contracts.Topologies;

namespace Rotamo.Contracts.Events.Fleet;

/// <summary>The vehicle could not be unlocked for a ride.</summary>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="RideId">The ride.</param>
/// <param name="Reason">Why it failed.</param>
/// <param name="FailedAt">When it failed.</param>
public sealed record VehicleUnlockFailed(
    Guid VehicleId,
    Guid RideId,
    string Reason,
    DateTimeOffset FailedAt) : IIntegrationEvent
{
    /// <inheritdoc />
    public static string Exchange => ExchangeNames.Fleet;

    /// <inheritdoc />
    public static string Type => "vehicle.unlock-failed.v1";
}
