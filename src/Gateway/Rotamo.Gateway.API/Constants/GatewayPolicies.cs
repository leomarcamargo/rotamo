namespace Rotamo.Gateway.API.Constants;

/// <summary>The names of the policies the routes of the gateway refer to in <c>appsettings.json</c>.</summary>
public static class GatewayPolicies
{
    /// <summary>Any signed-in caller. The API behind the route checks the role, the scope and the owner.</summary>
    public const string Authenticated = "authenticated";

    /// <summary>The CORS policy applied to every route.</summary>
    public const string Cors = "gateway";
}
