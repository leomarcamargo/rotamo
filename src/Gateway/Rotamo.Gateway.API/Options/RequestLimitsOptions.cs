using System.ComponentModel.DataAnnotations;

namespace Rotamo.Gateway.API.Options;

/// <summary>Settings of the request size, read from <c>Gateway:RequestLimits</c>.</summary>
public sealed class RequestLimitsOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Gateway:RequestLimits";

    /// <summary>Gets or sets the largest body, in bytes, of a route that sets no limit of its own.</summary>
    [Range(1, int.MaxValue)]
    public long DefaultBodyBytes { get; set; } = 1024 * 1024;
}
