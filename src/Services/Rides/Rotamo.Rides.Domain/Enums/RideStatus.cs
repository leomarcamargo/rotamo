namespace Rotamo.Rides.Domain.Enums;

/// <summary>The stage of a ride.</summary>
public enum RideStatus
{
    /// <summary>Requested, waiting for the vehicle to be unlocked.</summary>
    Pending,

    /// <summary>In progress.</summary>
    InProgress,

    /// <summary>Ended by the account.</summary>
    Finished,

    /// <summary>Cancelled before the end.</summary>
    Cancelled,

    /// <summary>Could not start.</summary>
    Failed,
}
