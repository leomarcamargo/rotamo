using Rotamo.Domain.Core.Entities;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Fleet.Domain.Enums;

namespace Rotamo.Fleet.Domain.Entities;

/// <summary>
/// The record of a vehicle held for a ride. The ride identifies it, so a ride never gets two. It changes together with
/// its vehicle, whose row version protects both.
/// </summary>
public sealed class Reservation : AuditableEntity
{
    // Used by Entity Framework.
    private Reservation()
    {
    }

    /// <summary>The ride that asked for the vehicle.</summary>
    public Guid RideId { get; private set; }

    /// <summary>The reserved vehicle.</summary>
    public Guid VehicleId { get; private set; }

    /// <summary>Until when the ride can be confirmed.</summary>
    public DateTimeOffset ExpiresAt { get; private set; }

    /// <summary>The current state.</summary>
    public ReservationStatus Status { get; private set; }

    /// <summary>The version of the ride in the last event applied to this reservation, zero before the first one.</summary>
    public long RideVersion { get; private set; }

    /// <summary>
    /// Takes note of an event of the ride. An event that carries a version no newer than the last one applied arrived
    /// late or twice, and its effect must be dropped.
    /// </summary>
    /// <param name="rideVersion">The aggregate version in the envelope of the event.</param>
    /// <returns><see langword="true"/> when the event is newer and has to be applied.</returns>
    public bool TryAccept(long rideVersion)
    {
        if (rideVersion <= RideVersion)
            return false;

        RideVersion = rideVersion;

        return true;
    }

    /// <summary>Whether the reservation still holds its vehicle.</summary>
    /// <param name="timeProvider">The clock.</param>
    /// <returns><see langword="true"/> when confirmed, or active and not past its deadline.</returns>
    public bool Holds(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        return Status == ReservationStatus.Confirmed ||
            (Status == ReservationStatus.Active && ExpiresAt > timeProvider.GetUtcNow());
    }

    /// <summary>Records that the ride started.</summary>
    /// <exception cref="BusinessException">The reservation is not active.</exception>
    public void Confirm()
    {
        if (Status != ReservationStatus.Active)
            throw Refused("be confirmed");

        Status = ReservationStatus.Confirmed;
    }

    /// <summary>Records that the ride gave the vehicle up.</summary>
    /// <exception cref="BusinessException">The reservation is neither active nor confirmed.</exception>
    public void Release()
    {
        if (Status is not (ReservationStatus.Active or ReservationStatus.Confirmed))
            throw Refused("be released");

        Status = ReservationStatus.Released;
    }

    /// <summary>Records that the ride was not confirmed in time.</summary>
    /// <exception cref="BusinessException">The reservation is not active.</exception>
    public void Expire()
    {
        if (Status != ReservationStatus.Active)
            throw Refused("expire");

        Status = ReservationStatus.Expired;
    }

    // Only a vehicle creates reservations, when it is reserved.
    internal static Reservation Create(
        Guid rideId,
        Guid vehicleId,
        DateTimeOffset expiresAt) =>
        new()
        {
            RideId = rideId,
            VehicleId = vehicleId,
            ExpiresAt = expiresAt,
            Status = ReservationStatus.Active,
        };

    private BusinessException Refused(string action) =>
        new($"Reservation of ride '{RideId}' cannot {action} while its status is {Status}");
}
