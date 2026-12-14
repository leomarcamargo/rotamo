using System.ComponentModel.DataAnnotations;

namespace Rotamo.Gateway.API.Options;

/// <summary>Settings of the rate limiting, read from <c>Gateway:RateLimiting</c>.</summary>
public sealed class RateLimitingOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Gateway:RateLimiting";

    /// <summary>Gets or sets how many requests one signed-in user may send in a window.</summary>
    [Range(1, int.MaxValue)]
    public int UserPermitLimit { get; set; } = 120;

    /// <summary>Gets or sets how many requests one IP address may send in a window, signed in or not.</summary>
    [Range(1, int.MaxValue)]
    public int IpPermitLimit { get; set; } = 300;

    /// <summary>Gets or sets the length of a window.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(1);
}
