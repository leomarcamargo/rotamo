namespace Rotamo.Gateway.API.Constants;

/// <summary>The headers the gateway reads or sets.</summary>
public static class GatewayHeaders
{
    /// <summary>The correlation id of the request, kept by the gateway and passed to the service behind it.</summary>
    public const string CorrelationId = "X-Correlation-Id";
}
