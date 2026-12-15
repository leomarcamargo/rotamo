using Microsoft.Extensions.Options;
using Rotamo.Fleet.Application.Options;
using Rotamo.Fleet.Application.Services.Abstractions;
using Rotamo.Fleet.Application.Services.Results;
using Rotamo.Fleet.Domain.Entities;

namespace Rotamo.Fleet.Application.Services;

/// <summary>
/// The simulated <see cref="IVehicleLocker"/>: every command succeeds, except the unlock of a vehicle whose plate is in
/// <see cref="FakeTelematicsOptions.UnlockFailurePlates"/>.
/// </summary>
/// <param name="fakeTelematicsOptions">The plates that refuse to unlock.</param>
public sealed class FakeVehicleLocker(IOptions<FakeTelematicsOptions> fakeTelematicsOptions) : IVehicleLocker
{
    /// <inheritdoc />
    public Task<TelematicsResult> UnlockAsync(
        Vehicle vehicle,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(vehicle);

        var refuses = fakeTelematicsOptions.Value.UnlockFailurePlates.Contains(vehicle.Plate, StringComparer.OrdinalIgnoreCase);
        var result = refuses
            ? TelematicsResult.Failure($"The telematics unit of vehicle '{vehicle.Plate}' did not answer the unlock")
            : TelematicsResult.Success;

        return Task.FromResult(result);
    }

    /// <inheritdoc />
    public Task<TelematicsResult> LockAsync(
        Vehicle vehicle,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(vehicle);

        return Task.FromResult(TelematicsResult.Success);
    }
}
