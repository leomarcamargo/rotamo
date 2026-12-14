namespace Rotamo.Gateway.API.Options;

/// <summary>Settings of CORS, read from <c>Gateway:Cors</c>.</summary>
public sealed class EdgeCorsOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Gateway:Cors";

    /// <summary>Gets or sets the origins that may call the gateway from a browser. Empty means none.</summary>
    public string[] AllowedOrigins { get; set; } = [];
}
