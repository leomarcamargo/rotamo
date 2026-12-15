namespace Rotamo.Fleet.Application.Services.Results;

/// <summary>The answer of the telematics provider to a lock or unlock command.</summary>
/// <param name="Succeeded">Whether the vehicle did what was asked.</param>
/// <param name="Reason">Why it did not, when it did not.</param>
public sealed record TelematicsResult(
    bool Succeeded,
    string? Reason)
{
    /// <summary>The vehicle did what was asked.</summary>
    public static TelematicsResult Success { get; } = new(true, null);

    /// <summary>Creates a refusal.</summary>
    /// <param name="reason">Why the vehicle did not do what was asked.</param>
    /// <returns>The refusal.</returns>
    public static TelematicsResult Failure(string reason) => new(false, reason);
}
