using System.ComponentModel.DataAnnotations;

namespace Rotamo.Rides.Application.Options;

/// <summary>How long a ride may wait for its vehicle to be unlocked and how often the stale ones are failed.</summary>
public sealed class PendingRideOptions
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "PendingRides";

    /// <summary>
    /// How long a ride may stay pending. Keep it shorter than the reservation of Fleet, so the ride fails before Fleet
    /// releases the vehicle by itself.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00", ParseLimitsInInvariantCulture = true)]
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>How often the stale pending rides are looked for.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00", ParseLimitsInInvariantCulture = true)]
    public TimeSpan SweepInterval { get; set; } = TimeSpan.FromSeconds(30);
}
