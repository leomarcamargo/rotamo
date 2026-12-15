using Rotamo.Domain.Core.Abstractions;
using Rotamo.Domain.Core.Entities;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Rides.Domain.Enums;

namespace Rotamo.Rides.Domain.Entities;

/// <summary>The use of a vehicle by an account, from the request to the end.</summary>
public sealed class Ride : AuditableEntity, IVersioned
{
    // Used by Entity Framework.
    private Ride()
    {
    }

    /// <summary>The identifier.</summary>
    public Guid Id { get; private set; }

    /// <summary>The vehicle used.</summary>
    public Guid VehicleId { get; private set; }

    /// <summary>The account who uses the vehicle.</summary>
    public Guid AccountId { get; private set; }

    /// <summary>The current state.</summary>
    public RideStatus Status { get; private set; }

    /// <summary>When the ride started, once it is in progress.</summary>
    public DateTimeOffset? StartedAt { get; private set; }

    /// <summary>When the ride was finished, cancelled or failed.</summary>
    public DateTimeOffset? FinishedAt { get; private set; }

    /// <summary>The odometer of the vehicle in kilometers at the end, once the ride is finished.</summary>
    public decimal? OdometerKm { get; private set; }

    /// <summary>The battery or fuel level from 0 to 100 at the end, once the ride is finished.</summary>
    public int? EnergyPercent { get; private set; }

    /// <summary>Why the ride failed, once it failed.</summary>
    public string? FailureReason { get; private set; }

    /// <summary>
    /// The number of changes of the ride, from 1 at the request. It travels with every event of the ride, so a consumer
    /// can drop a message that arrives after a newer one.
    /// </summary>
    public long Version { get; private set; }

    /// <inheritdoc />
    public byte[] RowVersion { get; private set; } = [];

    /// <summary>Whether the ride holds its vehicle and its account: it is pending or in progress.</summary>
    public bool IsActive => Status is RideStatus.Pending or RideStatus.InProgress;

    /// <summary>Requests a ride. It is pending until it starts.</summary>
    /// <param name="vehicleId">The vehicle to use.</param>
    /// <param name="accountId">The account who uses it.</param>
    /// <returns>The new ride.</returns>
    public static Ride Request(
        Guid vehicleId,
        Guid accountId)
    {
        if (vehicleId == Guid.Empty)
            throw new ArgumentException("A ride needs a vehicle.", nameof(vehicleId));

        if (accountId == Guid.Empty)
            throw new ArgumentException("A ride needs an account.", nameof(accountId));

        return new Ride
        {
            Id = Guid.CreateVersion7(),
            VehicleId = vehicleId,
            AccountId = accountId,
            Status = RideStatus.Pending,
            Version = 1,
        };
    }

    /// <summary>Starts a pending ride.</summary>
    /// <param name="timeProvider">The clock.</param>
    /// <exception cref="BusinessException">The ride is not pending.</exception>
    public void Start(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        if (Status != RideStatus.Pending)
            throw Refused("start");

        Status = RideStatus.InProgress;
        StartedAt = timeProvider.GetUtcNow();
        Version++;
    }

    /// <summary>Checks that the ride can be finished, so a caller can refuse before it gathers the readings.</summary>
    /// <exception cref="BusinessException">The ride is not in progress.</exception>
    public void EnsureCanFinish()
    {
        if (Status != RideStatus.InProgress)
            throw Refused("finish");
    }

    /// <summary>Finishes a ride in progress.</summary>
    /// <param name="odometerKm">The odometer of the vehicle in kilometers.</param>
    /// <param name="energyPercent">The battery or fuel level, from 0 to 100.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <exception cref="BusinessException">The ride is not in progress.</exception>
    public void Finish(
        decimal odometerKm,
        int energyPercent,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentOutOfRangeException.ThrowIfNegative(odometerKm);
        ArgumentOutOfRangeException.ThrowIfLessThan(energyPercent, 0);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(energyPercent, 100);

        EnsureCanFinish();

        Status = RideStatus.Finished;
        OdometerKm = odometerKm;
        EnergyPercent = energyPercent;
        FinishedAt = timeProvider.GetUtcNow();
        Version++;
    }

    /// <summary>Cancels a ride that is pending or in progress.</summary>
    /// <param name="timeProvider">The clock.</param>
    /// <exception cref="BusinessException">The ride is not active.</exception>
    public void Cancel(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        if (!IsActive)
            throw Refused("cancel");

        Status = RideStatus.Cancelled;
        FinishedAt = timeProvider.GetUtcNow();
        Version++;
    }

    /// <summary>Fails a pending ride, for instance because the vehicle could not be unlocked.</summary>
    /// <param name="reason">Why the ride failed.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <exception cref="BusinessException">The ride is not pending.</exception>
    public void Fail(
        string reason,
        TimeProvider timeProvider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentNullException.ThrowIfNull(timeProvider);

        if (Status != RideStatus.Pending)
            throw Refused("fail");

        Status = RideStatus.Failed;
        FailureReason = reason;
        FinishedAt = timeProvider.GetUtcNow();
        Version++;
    }

    private BusinessException Refused(string action) =>
        new($"Ride '{Id}' cannot {action} while it is {Status}");
}
