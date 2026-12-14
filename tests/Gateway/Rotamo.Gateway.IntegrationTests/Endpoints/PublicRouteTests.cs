using System.Net;
using Rotamo.Gateway.IntegrationTests.Fixtures;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Tokens;
using Shouldly;

namespace Rotamo.Gateway.IntegrationTests.Endpoints;

[Collection(GatewayDefinition.Name)]
public sealed class PublicRouteTests(GatewayFactory gatewayFactory)
{
    private const string Id = "00000000-0000-0000-0000-000000000001";

    [Theory]
    [InlineData("GET", "/api/v1/rides", "rides")]
    [InlineData("POST", "/api/v1/rides", "rides")]
    [InlineData("PATCH", $"/api/v1/rides/{Id}/finish", "rides")]
    [InlineData("GET", $"/api/v1/rides/vehicle/{Id}", "rides")]
    [InlineData("GET", "/api/v1/me", "accounts")]
    [InlineData("PUT", "/api/v1/me/photo", "accounts")]
    [InlineData("PUT", "/api/v1/me/documents/driver-license", "accounts")]
    [InlineData("GET", "/api/v1/me/payment-methods", "accounts")]
    [InlineData("GET", "/api/v1/accounts", "accounts")]
    [InlineData("GET", $"/api/v1/accounts/{Id}", "accounts")]
    [InlineData("GET", $"/api/v1/accounts/{Id}/status-history", "accounts")]
    [InlineData("GET", $"/api/v1/accounts/{Id}/documents", "accounts")]
    [InlineData("POST", $"/api/v1/accounts/{Id}/block", "accounts")]
    [InlineData("POST", $"/api/v1/accounts/{Id}/unblock", "accounts")]
    [InlineData("GET", "/api/v1/vehicles", "fleet")]
    [InlineData("POST", "/api/v1/vehicles", "fleet")]
    [InlineData("PUT", $"/api/v1/vehicles/{Id}", "fleet")]
    [InlineData("PUT", "/api/v1/me", "accounts")]
    [InlineData("DELETE", "/api/v1/me/photo", "accounts")]
    [InlineData("GET", $"/api/v1/vehicles/{Id}", "fleet")]
    [InlineData("GET", $"/api/v1/vehicles/{Id}/status", "fleet")]
    [InlineData("POST", $"/api/v1/vehicles/{Id}/maintenance", "fleet")]
    [InlineData("DELETE", $"/api/v1/vehicles/{Id}/maintenance", "fleet")]
    public async Task Send_WhenTheRouteIsPublicAndTheTokenIsValid_ShouldReachTheServiceWithTheToken(
        string method,
        string path,
        string service)
    {
        gatewayFactory.Backend.Clear();
        var token = TestTokenIssuer.ForUser(Guid.CreateVersion7(), Audiences.RidesApi, Roles.Account);
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        request.Headers.Authorization = new("Bearer", token);

        using var response = await gatewayFactory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        gatewayFactory.Backend.Last.ShouldNotBeNull();
        gatewayFactory.Backend.Last.Uri.Host.ShouldBe(service);
        gatewayFactory.Backend.Last.Uri.AbsolutePath.ShouldBe(path);
        gatewayFactory.Backend.Last.Authorization.ShouldBe($"Bearer {token}");
    }

    [Theory]
    [InlineData("POST", $"/api/v1/vehicles/{Id}/reservations")]
    [InlineData("PUT", $"/api/v1/vehicles/{Id}/reservations/{Id}/confirmation")]
    [InlineData("DELETE", $"/api/v1/vehicles/{Id}/reservations/{Id}")]
    [InlineData("GET", $"/api/v1/vehicles/{Id}/telemetry/latest")]
    [InlineData("GET", $"/api/v1/accounts/{Id}/payment-method")]
    [InlineData("GET", $"/api/v1/accounts/{Id}/contact")]
    [InlineData("GET", $"/api/v1/accounts/{Id}/status")]
    [InlineData("POST", "/api/v1/files")]
    [InlineData("GET", $"/api/v1/files/{Id}")]
    [InlineData("POST", "/api/v1/files/urls")]
    [InlineData("PUT", $"/api/v1/files/{Id}/confirmation")]
    [InlineData("DELETE", $"/api/v1/files/{Id}")]
    [InlineData("DELETE", "/api/v1/files")]
    [InlineData("PUT", $"/api/v1/vehicles/{Id}/photo")]
    [InlineData("DELETE", $"/api/v1/vehicles/{Id}/photo")]
    [InlineData("GET", "/ops/dead-letters")]
    [InlineData("GET", "/accounts/health")]
    [InlineData("GET", "/fleet/health")]
    [InlineData("GET", "/api/v1/billing/invoices")]
    public async Task Send_WhenTheRouteIsInternal_ShouldAnswerNotFoundEvenWithAValidToken(
        string method,
        string path)
    {
        gatewayFactory.Backend.Clear();
        var token = TestTokenIssuer.ForUser(Guid.CreateVersion7(), Audiences.RidesApi, Roles.Account, Roles.Admin);
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        request.Headers.Authorization = new("Bearer", token);

        using var response = await gatewayFactory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        gatewayFactory.Backend.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Get_WhenTheRouteIsInternalAndThereIsNoToken_ShouldAnswerNotFoundAndNotRevealTheRoute()
    {
        using var response = await gatewayFactory.CreateClient().GetAsync($"/api/v1/accounts/{Id}/payment-method", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetHealth_ShouldAnswerOkFromTheGatewayItself()
    {
        gatewayFactory.Backend.Clear();

        using var response = await gatewayFactory.CreateClient().GetAsync("/health", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        gatewayFactory.Backend.Requests.ShouldBeEmpty();
    }
}
