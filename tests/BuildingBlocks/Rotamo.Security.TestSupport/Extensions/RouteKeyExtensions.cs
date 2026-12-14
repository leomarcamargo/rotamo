using System.Text.RegularExpressions;

namespace Rotamo.Security.TestSupport.Extensions;

/// <summary>Turns the route key of the inventory (<c>GET /api/v1/vehicles/{id:guid}</c>) into a request.</summary>
public static partial class RouteKeyExtensions
{
    /// <summary>Creates a request for the route, with a new identifier in each parameter and no body.</summary>
    /// <param name="routeKey">The method and the route template, separated by a space.</param>
    /// <returns>The request, with an idempotency key for the routes that ask for one.</returns>
    public static HttpRequestMessage ToRequest(this string routeKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(routeKey);

        var parts = routeKey.Split(' ', 2);
        var path = ParameterPattern().Replace(parts[1], _ => Guid.CreateVersion7().ToString());

        var request = new HttpRequestMessage(new HttpMethod(parts[0]), path);
        request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        return request;
    }

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex ParameterPattern();
}
