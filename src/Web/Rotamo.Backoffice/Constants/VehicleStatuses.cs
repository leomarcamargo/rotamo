namespace Rotamo.Backoffice.Constants;

/// <summary>The statuses of a vehicle, as the Fleet API names them.</summary>
public static class VehicleStatuses
{
    /// <summary>Offered to riders.</summary>
    public const string Available = "Available";

    /// <summary>Held for a ride that has not started.</summary>
    public const string Reserved = "Reserved";

    /// <summary>In a ride.</summary>
    public const string InRide = "InRide";

    /// <summary>Taken out for maintenance.</summary>
    public const string Maintenance = "Maintenance";

    /// <summary>Not offered to riders.</summary>
    public const string Unavailable = "Unavailable";

    /// <summary>All the statuses, for the filter.</summary>
    public static readonly IReadOnlyList<string> All = [Available, Reserved, InRide, Maintenance, Unavailable];
}
