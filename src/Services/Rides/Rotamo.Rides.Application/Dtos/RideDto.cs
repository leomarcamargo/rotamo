using Rotamo.Rides.Domain.Enums;

namespace Rotamo.Rides.Application.Dtos;

/// <summary>A ride as returned by the use cases.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="VehicleId">The vehicle used.</param>
/// <param name="AccountId">The account who uses the vehicle.</param>
/// <param name="Status">The current status.</param>
/// <param name="StartedAt">When it started, once in progress.</param>
/// <param name="FinishedAt">When it was finished, cancelled or failed.</param>
/// <param name="OdometerKm">The odometer in kilometers at the end, once finished.</param>
/// <param name="EnergyPercent">The battery or fuel level at the end, once finished.</param>
/// <param name="FailureReason">Why it failed, once failed.</param>
public sealed record RideDto(
    Guid Id,
    Guid VehicleId,
    Guid AccountId,
    RideStatus Status,
    DateTimeOffset? StartedAt,
    DateTimeOffset? FinishedAt,
    decimal? OdometerKm,
    int? EnergyPercent,
    string? FailureReason);
