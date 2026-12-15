namespace Rotamo.Fleet.Application.Options;

/// <summary>Settings of the simulated telematics provider, which stays until the real adapters of v0.5.</summary>
public sealed class FakeTelematicsOptions
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "FakeTelematics";

    /// <summary>The license plates whose unit refuses to unlock, to exercise the failure path of a ride.</summary>
    public List<string> UnlockFailurePlates { get; set; } = [];
}
