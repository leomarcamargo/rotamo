using System.Net;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Rides.IntegrationTests.Fixtures;
using Rotamo.Security.TestSupport.Extensions;
using Rotamo.Security.TestSupport.Tokens;
using Shouldly;

namespace Rotamo.Rides.IntegrationTests.Endpoints;

/// <summary>Every route of Rides with what it asks of the caller. A route without a row fails the coverage test.</summary>
[Collection(RidesApiDefinition.Name)]
public sealed class RidesAuthorizationMatrixTests(RidesApiFactory ridesApiFactory)
{
    private static readonly RouteAccess _account = RouteAccess.ForRoles(Audiences.RidesApi, Roles.Account);

    private static readonly Dictionary<string, RouteAccess> _matrix = new()
    {
        ["GET /api/v1/rides"] = _account,
        ["POST /api/v1/rides"] = _account,
        ["GET /api/v1/rides/vehicle/{vehicleId:guid}"] = _account,
        ["GET /api/v1/rides/{id:guid}"] = _account,
        ["PATCH /api/v1/rides/{id:guid}/finish"] = _account,
        ["PATCH /api/v1/rides/{id:guid}/cancel"] = _account,
    };

    public static TheoryData<string> Routes => new(_matrix.Keys);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void Matrix_ShouldCoverEveryRouteOfTheApi()
    {
        var routes = ridesApiFactory.Services.ListApiRoutes();

        routes.ShouldBe([.. _matrix.Keys.Order(StringComparer.Ordinal)]);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Route_WhenThereIsNoToken_ShouldReturnUnauthorized(string routeKey)
    {
        using var client = ridesApiFactory.CreateClient();
        using var request = routeKey.ToRequest();

        using var response = await client.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Route_WhenTheTokenIsForAnotherApi_ShouldReturnUnauthorized(string routeKey)
    {
        using var client = ridesApiFactory.CreateClient();
        using var request = routeKey.ToRequest();
        request.Headers.Authorization = new("Bearer", _matrix[routeKey].AllowedToken(Audiences.BillingApi));

        using var response = await client.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Route_WhenTheCallerLacksTheRoleScopeOrClient_ShouldReturnForbidden(string routeKey)
    {
        using var client = ridesApiFactory.CreateClient();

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
        using var client = ridesApiFactory.CreateClient();
        using var request = routeKey.ToRequest();
        request.Headers.Authorization = new("Bearer", _matrix[routeKey].AllowedToken());

        using var response = await client.SendAsync(request, Cancellation);

        // The route is reached: the answer may be 400 or 404 for the empty request, but never 401 or 403.
        response.StatusCode.ShouldNotBe(HttpStatusCode.Unauthorized);
        response.StatusCode.ShouldNotBe(HttpStatusCode.Forbidden);
    }
}
