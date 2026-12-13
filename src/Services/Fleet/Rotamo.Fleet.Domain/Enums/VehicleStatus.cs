namespace Rotamo.Fleet.Domain.Enums;

/// <summary>The state of a vehicle. It changes only through the transitions of the vehicle.</summary>
public enum VehicleStatus
{
    /// <summary>Free to be reserved.</summary>
    Available,

    /// <summary>Held for a ride that has not started yet.</summary>
    Reserved,

    /// <summary>Being used in a ride.</summary>
    InRide,

    /// <summary>Taken out for maintenance.</summary>
    Maintenance,

    /// <summary>Not offered to users.</summary>
    Unavailable,
}
