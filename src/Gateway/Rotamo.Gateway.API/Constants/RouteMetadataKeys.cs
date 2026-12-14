namespace Rotamo.Gateway.API.Constants;

/// <summary>The keys of the <c>Metadata</c> of a route in <c>appsettings.json</c>.</summary>
public static class RouteMetadataKeys
{
    /// <summary>The largest request body, in bytes, the route accepts. Without it the default limit applies.</summary>
    public const string MaxRequestBodyBytes = "MaxRequestBodyBytes";
}
