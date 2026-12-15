using Rotamo.Fleet.Application.Services.Results;
using Rotamo.Fleet.Domain.Entities;

namespace Rotamo.Fleet.Application.Services.Abstractions;

/// <summary>
/// Locks and unlocks a vehicle through its telematics unit. Both commands are idempotent: asking for a state the
/// vehicle already has succeeds. The provider behind it is simulated.
/// </summary>
public interface IVehicleLocker
{
    /// <summary>Unlocks the vehicle so a rider can open it.</summary>
    /// <param name="vehicle">The vehicle.</param>
    /// <param name="cancellationToken">Cancels the command.</param>
    /// <returns>Whether the vehicle was unlocked.</returns>
    Task<TelematicsResult> UnlockAsync(
        Vehicle vehicle,
        CancellationToken cancellationToken);

    /// <summary>Locks the vehicle after a ride.</summary>
    /// <param name="vehicle">The vehicle.</param>
    /// <param name="cancellationToken">Cancels the command.</param>
    /// <returns>Whether the vehicle was locked.</returns>
    Task<TelematicsResult> LockAsync(
        Vehicle vehicle,
        CancellationToken cancellationToken);
}
