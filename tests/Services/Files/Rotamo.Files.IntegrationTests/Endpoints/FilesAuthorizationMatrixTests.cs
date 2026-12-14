using System.Net;
using Rotamo.Files.IntegrationTests.Fixtures;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Extensions;
using Rotamo.Security.TestSupport.Tokens;
using Shouldly;

namespace Rotamo.Files.IntegrationTests.Endpoints;

/// <summary>Every route of Files with what it asks of the caller. A route without a row fails the coverage test.</summary>
[Collection(FilesApiDefinition.Name)]
public sealed class FilesAuthorizationMatrixTests(FilesApiFactory filesApiFactory)
{
    private static readonly RouteAccess _write = RouteAccess.ForScope(Audiences.FilesApi, Scopes.FilesWrite);
    private static readonly RouteAccess _read = RouteAccess.ForScope(Audiences.FilesApi, Scopes.FilesRead);
    private static readonly RouteAccess _delete = RouteAccess.ForScope(Audiences.FilesApi, Scopes.FilesDelete);

    private static readonly Dictionary<string, RouteAccess> _matrix = new()
    {
        ["POST /api/v1/files"] = _write,
        ["GET /api/v1/files/{id:guid}"] = _read,
        ["POST /api/v1/files/urls"] = _read,
        ["PUT /api/v1/files/{id:guid}/confirmation"] = _write,
        ["DELETE /api/v1/files/{id:guid}"] = _delete,
        ["DELETE /api/v1/files"] = _delete,
    };

    public static TheoryData<string> Routes => new(_matrix.Keys);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void Matrix_ShouldCoverEveryRouteOfTheApi()
    {
        var routes = filesApiFactory.Services.ListApiRoutes();

        routes.ShouldBe([.. _matrix.Keys.Order(StringComparer.Ordinal)]);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Route_WhenThereIsNoToken_ShouldReturnUnauthorized(string routeKey)
    {
        using var client = filesApiFactory.CreateClient();
        using var request = routeKey.ToRequest();

        using var response = await client.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Route_WhenTheTokenIsForAnotherApi_ShouldReturnUnauthorized(string routeKey)
    {
        using var client = filesApiFactory.CreateClient();
        using var request = routeKey.ToRequest();
        request.Headers.Authorization = new("Bearer", _matrix[routeKey].AllowedToken(Audiences.BillingApi));

        using var response = await client.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Route_WhenTheCallerLacksTheRoleScopeOrClient_ShouldReturnForbidden(string routeKey)
    {
        using var client = filesApiFactory.CreateClient();

        foreach (var token in _matrix[routeKey].DeniedTokens())
        {
            using var request = routeKey.ToRequest();
            request.Headers.Authorization = new("Bearer", token);

            using var response = await client.SendAsync(request, Cancellation);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Route_WhenTheCallerMeetsTheRequirement_ShouldPassAuthorization(string routeKey)
    {
        using var client = filesApiFactory.CreateClient();
        using var request = routeKey.ToRequest();
        request.Headers.Authorization = new("Bearer", _matrix[routeKey].AllowedToken());

        using var response = await client.SendAsync(request, Cancellation);

        // The route is reached: the answer may be 400 or 404 for the empty request, but never 401 or 403.
        response.StatusCode.ShouldNotBe(HttpStatusCode.Unauthorized);
        response.StatusCode.ShouldNotBe(HttpStatusCode.Forbidden);
    }
}
