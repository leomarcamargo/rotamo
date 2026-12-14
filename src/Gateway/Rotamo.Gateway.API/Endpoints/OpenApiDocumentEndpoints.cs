using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Rotamo.Gateway.API.Options;

namespace Rotamo.Gateway.API.Endpoints;

/// <summary>
/// Serves the OpenAPI document of each service under <c>/openapi/{name}.json</c>, for the API reference. It is not a
/// proxy route: the gateway fetches the document itself, so the services publish nothing else and the address of the
/// service in the document is replaced by the one of the gateway.
/// </summary>
public static class OpenApiDocumentEndpoints
{
    /// <summary>The name of the HTTP client that reads the documents.</summary>
    public const string HttpClientName = "openapi-documents";

    /// <summary>The path of the document of a service, with the name of the service as the argument.</summary>
    public const string RoutePattern = "/openapi/{name}.json";

    private const string ServiceDocumentPath = "/openapi/v1.json";

    /// <summary>Maps the route of the documents.</summary>
    /// <param name="app">The route builder.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IEndpointRouteBuilder MapOpenApiDocumentEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGet(RoutePattern, GetDocumentAsync)
            .ExcludeFromDescription()
            .AllowAnonymous();

        return app;
    }

    private static async Task<IResult> GetDocumentAsync(
        string name,
        IOptions<ApiReferenceOptions> apiReferenceOptions,
        IHttpClientFactory httpClientFactory,
        CancellationToken cancellationToken)
    {
        var settings = apiReferenceOptions.Value;
        var known = settings.Documents.TryGetValue(name, out var address);

        if (!known)
            return TypedResults.NotFound();

        var client = httpClientFactory.CreateClient(HttpClientName);
        var documentUri = new Uri($"{address!.TrimEnd('/')}{ServiceDocumentPath}");
        using var response = await client.GetAsync(documentUri, cancellationToken);

        if (!response.IsSuccessStatusCode)
            return TypedResults.Problem($"The service '{name}' did not return its document.", statusCode: StatusCodes.Status502BadGateway);

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var document = JsonNode.Parse(json);

        if (document is not JsonObject root)
            return TypedResults.Problem($"The document of '{name}' is not valid.", statusCode: StatusCodes.Status502BadGateway);

        root["servers"] = new JsonArray(new JsonObject { ["url"] = settings.PublicUrl });

        return TypedResults.Content(root.ToJsonString(), "application/json");
    }
}
