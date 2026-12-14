using System.Net;
using Rotamo.Gateway.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Gateway.IntegrationTests.Endpoints;

[Collection(GatewayDefinition.Name)]
public sealed class CorsTests(GatewayFactory gatewayFactory)
{
    [Fact]
    public async Task Options_WhenTheOriginIsAllowed_ShouldAnswerThePreflightWithoutAToken()
    {
        gatewayFactory.Backend.Clear();
        using var request = Preflight("http://localhost:5100");

        using var response = await gatewayFactory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        response.Headers.GetValues("Access-Control-Allow-Origin").Single().ShouldBe("http://localhost:5100");
        gatewayFactory.Backend.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Options_WhenTheOriginIsNotAllowed_ShouldNotGrantAccess()
    {
        using var request = Preflight("http://evil.example");

        using var response = await gatewayFactory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);

        response.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();
    }

    private static HttpRequestMessage Preflight(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/rides");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        request.Headers.Add("Access-Control-Request-Headers", "authorization");

        return request;
    }
}
