using System.Net;
using Rotamo.Fleet.IntegrationTests.Fixtures;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Tokens;
using Shouldly;

namespace Rotamo.Fleet.IntegrationTests.Endpoints;

[Collection(FleetAuthorizationDefinition.Name)]
public sealed class FleetAuthorizationTests(FleetApiFactory fleetApiFactory)
{
    private static readonly Guid _vehicleId = Guid.NewGuid();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("GET", "/api/v1/vehicles")]
    [InlineData("GET", "/api/v1/vehicles/{id}/telemetry/latest")]
    [InlineData("POST", "/api/v1/vehicles/{id}/reservations")]
    [InlineData("PUT", "/api/v1/vehicles/{id}/reservations/{id}/confirmation")]
    [InlineData("DELETE", "/api/v1/vehicles/{id}/reservations/{id}")]
    public async Task Routes_WhenThereIsNoToken_ShouldReturnUnauthorized(
        string method,
        string route)
    {
        using var client = fleetApiFactory.CreateClient();

        var response = await SendAsync(client, method, route);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Reservation_WhenTheTokenHasNoReservationScope_ShouldReturnForbidden()
    {
        var token = TestTokenIssuer.ForService(ClientIds.Rides, Audiences.FleetApi, Scopes.FleetTelemetryRead);
        using var client = fleetApiFactory.CreateClientWithToken(token);

        var response = await SendAsync(client, "POST", "/api/v1/vehicles/{id}/reservations");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Reservation_WhenAnotherClientHoldsTheScope_ShouldReturnForbidden()
    {
        var token = TestTokenIssuer.ForService("rotamo-billing", Audiences.FleetApi, Scopes.FleetReservationsWrite);
        using var client = fleetApiFactory.CreateClientWithToken(token);

        var response = await SendAsync(client, "POST", "/api/v1/vehicles/{id}/reservations");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Reservation_WhenTheTokenIsForAnotherApi_ShouldReturnUnauthorized()
    {
        var token = TestTokenIssuer.ForService(ClientIds.Rides, Audiences.RidesApi, Scopes.FleetReservationsWrite);
        using var client = fleetApiFactory.CreateClientWithToken(token);

        var response = await SendAsync(client, "POST", "/api/v1/vehicles/{id}/reservations");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Reservation_WhenTheTokenIsFromTheRidesClientWithTheScope_ShouldBeAllowed()
    {
        using var client = fleetApiFactory.CreateRidesClient();

        var response = await SendAsync(client, "POST", "/api/v1/vehicles/{id}/reservations");

        // The vehicle does not exist, so the route is reached and answers 404.
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Vehicles_WhenTheUserIsAnAccount_ShouldReturnForbidden()
    {
        var token = TestTokenIssuer.ForUser(Guid.NewGuid(), Audiences.FleetApi, Roles.Account);
        using var client = fleetApiFactory.CreateClientWithToken(token);

        var response = await SendAsync(client, "GET", "/api/v1/vehicles");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData(Roles.FleetOperator)]
    [InlineData(Roles.Admin)]
    public async Task Vehicles_WhenTheUserIsAnOperatorOrAdmin_ShouldBeAllowed(string role)
    {
        var token = TestTokenIssuer.ForUser(Guid.NewGuid(), Audiences.FleetApi, role);
        using var client = fleetApiFactory.CreateClientWithToken(token);

        var response = await SendAsync(client, "GET", "/api/v1/vehicles");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Telemetry_WhenTheOperatorHasNoTelemetryScope_ShouldReturnForbidden()
    {
        using var client = fleetApiFactory.CreateOperatorClient();

        var response = await SendAsync(client, "GET", "/api/v1/vehicles/{id}/telemetry/latest");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        string method,
        string route)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), route.Replace("{id}", _vehicleId.ToString(), StringComparison.Ordinal));
        request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        return await client.SendAsync(request, Cancellation);
    }
}
