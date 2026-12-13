using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Accounts.Application.Options;
using Rotamo.Accounts.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Accounts.IntegrationTests.Endpoints;

/// <summary>
/// The in-memory test server does not enforce the size limit of a request, so these tests read the limit the route
/// declares. Kestrel applies it, and answers 413 before the form is read.
/// </summary>
[Collection(AccountsApiDefinition.Name)]
public sealed class PhotoRequestLimitTests(AccountsApiFactory accountsApiFactory)
{
    private const int MultipartFraming = 64 * 1024;

    [Fact]
    public void UploadPhoto_ShouldLimitTheWholeBodyToTheLargestPhotoPlusTheMultipartFraming()
    {
        var endpoint = RouteEndpoints().Single(candidate => IsRoute(candidate, "PUT", "/api/v1/me/photo"));

        var limit = endpoint.Metadata.GetMetadata<IRequestSizeLimitMetadata>();

        limit.ShouldNotBeNull().MaxRequestBodySize.ShouldBe(PhotoOptions.MaximumAllowedBytes + MultipartFraming);
    }

    [Fact]
    public void OtherRoutes_ShouldKeepTheDefaultLimit()
    {
        var withLimit = RouteEndpoints()
            .Where(candidate => candidate.Metadata.GetMetadata<IRequestSizeLimitMetadata>() is not null)
            .Select(candidate => candidate.RoutePattern.RawText)
            .ToList();

        withLimit.ShouldBe(["/api/v1/me/photo"]);
    }

    private IEnumerable<RouteEndpoint> RouteEndpoints() =>
        accountsApiFactory.Services.GetServices<EndpointDataSource>()
            .SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>();

    private static bool IsRoute(
        RouteEndpoint endpoint,
        string method,
        string pattern)
    {
        var methods = endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? [];
        return endpoint.RoutePattern.RawText == pattern && methods.Contains(method);
    }
}
