using System.Net;
using Rotamo.Gateway.IntegrationTests.Fixtures;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Tokens;
using Shouldly;

namespace Rotamo.Gateway.IntegrationTests.Endpoints;

[Collection(GatewayDefinition.Name)]
public sealed class AuthenticationTests(GatewayFactory gatewayFactory)
{
    [Theory]
    [InlineData("/api/v1/rides")]
    [InlineData("/api/v1/me")]
    [InlineData("/api/v1/accounts")]
    [InlineData("/api/v1/vehicles")]
    public async Task Get_WhenThereIsNoToken_ShouldAnswerUnauthorizedWithoutCallingTheService(string path)
    {
        gatewayFactory.Backend.Clear();

        using var response = await gatewayFactory.CreateClient().GetAsync(path, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        gatewayFactory.Backend.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Get_WhenTheTokenIsNotAJwt_ShouldAnswerUnauthorized()
    {
        gatewayFactory.Backend.Clear();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/rides");
        request.Headers.Authorization = new("Bearer", "not-a-token");

        using var response = await gatewayFactory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        gatewayFactory.Backend.Requests.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(Audiences.BillingApi)]
    [InlineData(Audiences.FilesApi)]
    [InlineData("rotamo-unknown-api")]
    public async Task Get_WhenTheTokenIsForAnApiTheGatewayDoesNotPublish_ShouldAnswerUnauthorized(string audience)
    {
        gatewayFactory.Backend.Clear();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/rides");
        request.Headers.Authorization = new("Bearer", TestTokenIssuer.ForUser(Guid.CreateVersion7(), audience, Roles.Account));

        using var response = await gatewayFactory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        gatewayFactory.Backend.Requests.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(Audiences.AccountsApi)]
    [InlineData(Audiences.FleetApi)]
    [InlineData(Audiences.RidesApi)]
    public async Task Get_WhenTheTokenIsForAnyPublishedApi_ShouldPassTheGateway(string audience)
    {
        gatewayFactory.Backend.Clear();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/rides");
        request.Headers.Authorization = new("Bearer", TestTokenIssuer.ForUser(Guid.CreateVersion7(), audience, Roles.Account));

        using var response = await gatewayFactory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
