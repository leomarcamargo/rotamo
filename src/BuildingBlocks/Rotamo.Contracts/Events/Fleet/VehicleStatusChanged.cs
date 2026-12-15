using Rotamo.Contracts.Topologies;

namespace Rotamo.Contracts.Events.Fleet;

/// <summary>The status of the vehicle changed. Statuses are text, so the contract does not depend on the Fleet domain.</summary>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="PreviousStatus">The status before the change.</param>
/// <param name="Status">The status after the change.</param>
/// <param name="ChangedAt">When the status changed.</param>
public sealed record VehicleStatusChanged(
    Guid VehicleId,
    string PreviousStatus,
    string Status,
    DateTimeOffset ChangedAt) : IIntegrationEvent
{
    /// <inheritdoc />
    public static string Exchange => ExchangeNames.Fleet;

    /// <inheritdoc />
    public static string Type => "vehicle.status-changed.v1";
}
