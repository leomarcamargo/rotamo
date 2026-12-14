using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Rotamo.Security.TestSupport.Extensions;

/// <summary>Lists the routes an API maps, so a test fails when a new route has no authorization case.</summary>
public static class RouteInventoryExtensions
{
    /// <summary>Lists every route under <c>/api/</c>, one entry per method, such as <c>GET /api/v1/vehicles/{id:guid}</c>.</summary>
    /// <param name="services">The services of the host under test.</param>
    /// <returns>The route keys, in ordinal order.</returns>
    public static IReadOnlyList<string> ListApiRoutes(this IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var endpointDataSource = services.GetRequiredService<EndpointDataSource>();

        return
        [
            .. endpointDataSource.Endpoints
                .OfType<RouteEndpoint>()
                .Select(endpoint => (Pattern: Normalize(endpoint.RoutePattern.RawText), endpoint.Metadata))
                .Where(route => route.Pattern.StartsWith("/api/", StringComparison.Ordinal))
                .SelectMany(route => route.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods
                    .Select(method => $"{method} {route.Pattern}"))
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal),
        ];
    }

    private static string Normalize(string? pattern)
    {
        var text = pattern ?? string.Empty;
        return text.Length > 1 ? text.TrimEnd('/') : text;
    }
}
