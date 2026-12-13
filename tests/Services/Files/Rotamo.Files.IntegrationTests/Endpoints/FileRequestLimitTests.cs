using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Files.Application.Options;
using Rotamo.Files.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Files.IntegrationTests.Endpoints;

/// <summary>
/// The in-memory test server does not enforce the size limit of a request, so these tests read the limit the route
/// declares. Kestrel applies it, and answers 413 before the form is read.
/// </summary>
[Collection(FilesApiDefinition.Name)]
public sealed class FileRequestLimitTests(FilesApiFactory filesApiFactory)
{
    private const int MultipartFraming = 64 * 1024;

    [Fact]
    public void UploadFile_ShouldLimitTheWholeBodyToTheLargestFileAllowedPlusTheMultipartFraming()
    {
        var endpoint = RouteEndpoints().Single(candidate => IsRoute(candidate, "POST", "/api/v1/files/"));

        var limit = endpoint.Metadata.GetMetadata<IRequestSizeLimitMetadata>();

        limit.ShouldNotBeNull().MaxRequestBodySize.ShouldBe(FolderPolicyOptions.MaximumAllowedBytes + MultipartFraming);
    }

    [Fact]
    public void MapFileEndpoints_ShouldLimitOnlyTheUpload()
    {
        var withLimit = RouteEndpoints()
            .Where(candidate => candidate.Metadata.GetMetadata<IRequestSizeLimitMetadata>() is not null)
            .Select(candidate => candidate.RoutePattern.RawText)
            .ToList();

        withLimit.ShouldBe(["/api/v1/files/"]);
    }

    private IEnumerable<RouteEndpoint> RouteEndpoints() =>
        filesApiFactory.Services
            .GetRequiredService<EndpointDataSource>()
            .Endpoints
            .OfType<RouteEndpoint>()
            .Where(candidate => candidate.RoutePattern.RawText?.StartsWith("/api/", StringComparison.Ordinal) == true);

    private static bool IsRoute(
        RouteEndpoint endpoint,
        string method,
        string pattern) =>
        endpoint.RoutePattern.RawText == pattern &&
        endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods.Contains(method);
}
