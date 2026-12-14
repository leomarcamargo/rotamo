using System.Net;
using Rotamo.Fleet.IntegrationTests.Fixtures;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Extensions;
using Rotamo.Security.TestSupport.Tokens;
using Shouldly;

namespace Rotamo.Fleet.IntegrationTests.Endpoints;

/// <summary>Every route of Fleet with what it asks of the caller. A route without a row fails the coverage test.</summary>
[Collection(FleetAuthorizationDefinition.Name)]
public sealed class FleetAuthorizationMatrixTests(FleetApiFactory fleetApiFactory)
{
    private static readonly RouteAccess _operator = RouteAccess.ForRoles(Audiences.FleetApi, Roles.FleetOperator, Roles.Admin);
    private static readonly RouteAccess _reservations = RouteAccess.ForScope(Audiences.FleetApi, Scopes.FleetReservationsWrite, ClientIds.Rides);
    private static readonly RouteAccess _telemetry = RouteAccess.ForScope(Audiences.FleetApi, Scopes.FleetTelemetryRead);

    private static readonly Dictionary<string, RouteAccess> _matrix = new()
    {
        ["GET /api/v1/vehicles"] = _operator,
        ["POST /api/v1/vehicles"] = _operator,
        ["GET /api/v1/vehicles/{id:guid}"] = _operator,
        ["PUT /api/v1/vehicles/{id:guid}"] = _operator,
        ["GET /api/v1/vehicles/{id:guid}/status"] = _operator,
        ["POST /api/v1/vehicles/{id:guid}/maintenance"] = _operator,
        ["DELETE /api/v1/vehicles/{id:guid}/maintenance"] = _operator,
        ["PUT /api/v1/vehicles/{id:guid}/photo"] = _operator,
        ["DELETE /api/v1/vehicles/{id:guid}/photo"] = _operator,
        ["GET /api/v1/vehicles/{id:guid}/telemetry/latest"] = _telemetry,
        ["POST /api/v1/vehicles/{id:guid}/reservations"] = _reservations,
        ["PUT /api/v1/vehicles/{id:guid}/reservations/{rideId:guid}/confirmation"] = _reservations,
        ["DELETE /api/v1/vehicles/{id:guid}/reservations/{rideId:guid}"] = _reservations,
    };

    public static TheoryData<string> Routes => new(_matrix.Keys);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void Matrix_ShouldCoverEveryRouteOfTheApi()
    {
        var routes = fleetApiFactory.Services.ListApiRoutes();

        routes.ShouldBe([.. _matrix.Keys.Order(StringComparer.Ordinal)]);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Route_WhenThereIsNoToken_ShouldReturnUnauthorized(string routeKey)
    {
        using var client = fleetApiFactory.CreateClient();
        using var request = routeKey.ToRequest();

        using var response = await client.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Route_WhenTheTokenIsForAnotherApi_ShouldReturnUnauthorized(string routeKey)
    {
        using var client = fleetApiFactory.CreateClient();
        using var request = routeKey.ToRequest();
        request.Headers.Authorization = new("Bearer", _matrix[routeKey].AllowedToken(Audiences.BillingApi));

        using var response = await client.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Route_WhenTheCallerLacksTheRoleScopeOrClient_ShouldReturnForbidden(string routeKey)
    {
        using var client = fleetApiFactory.CreateClient();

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
        using var client = fleetApiFactory.CreateClient();
        using var request = routeKey.ToRequest();
        request.Headers.Authorization = new("Bearer", _matrix[routeKey].AllowedToken());

        using var response = await client.SendAsync(request, Cancellation);

        // The route is reached: the answer may be 400 or 404 for the empty request, but never 401 or 403.
        response.StatusCode.ShouldNotBe(HttpStatusCode.Unauthorized);
        response.StatusCode.ShouldNotBe(HttpStatusCode.Forbidden);
    }
}
