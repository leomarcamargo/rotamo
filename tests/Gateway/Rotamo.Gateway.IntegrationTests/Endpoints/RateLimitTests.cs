using System.Net;
using Rotamo.Gateway.IntegrationTests.Fixtures;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Tokens;
using Shouldly;

namespace Rotamo.Gateway.IntegrationTests.Endpoints;

[Collection(GatewayDefinition.Name)]
public sealed class RateLimitTests(GatewayFactory gatewayFactory)
{
    [Fact]
    public async Task Get_WhenAUserExceedsTheUserLimit_ShouldAnswerTooManyRequestsWithRetryAfterAndLimitOnlyThatUser()
    {
        using var limited = gatewayFactory.WithWebHostBuilder(builder =>
            builder.UseSetting("Gateway:RateLimiting:UserPermitLimit", "2"));
        var client = limited.CreateClient();
        var busy = TestTokenIssuer.ForUser(Guid.CreateVersion7(), Audiences.RidesApi, Roles.Account);
        var other = TestTokenIssuer.ForUser(Guid.CreateVersion7(), Audiences.RidesApi, Roles.Account);

        var statuses = new List<HttpStatusCode>();
        HttpResponseMessage? refused = null;

        for (var attempt = 0; attempt < 3; attempt++)
        {
            var response = await GetAsync(client, busy);
            statuses.Add(response.StatusCode);
            refused = response;
        }

        statuses.ShouldBe([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests]);
        refused!.Headers.RetryAfter.ShouldNotBeNull();

        using var otherResponse = await GetAsync(client, other);
        otherResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Get_WhenAnAddressExceedsTheIpLimit_ShouldAnswerTooManyRequestsEvenWithoutAToken()
    {
        using var limited = gatewayFactory.WithWebHostBuilder(builder =>
            builder.UseSetting("Gateway:RateLimiting:IpPermitLimit", "2"));
        var client = limited.CreateClient();

        var statuses = new List<HttpStatusCode>();

        for (var attempt = 0; attempt < 3; attempt++)
        {
            using var response = await client.GetAsync("/api/v1/rides", TestContext.Current.CancellationToken);
            statuses.Add(response.StatusCode);
        }

        statuses.ShouldBe([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests]);
    }

    [Fact]
    public async Task Get_WhenTheCallerChangesXForwardedFor_ShouldStillShareTheIpLimit()
    {
        // Aspire turns the forwarded headers on in Compose; the gateway must not let a client choose its own address.
        using var limited = gatewayFactory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ForwardedHeaders_Enabled", "true");
            builder.UseSetting("Gateway:RateLimiting:IpPermitLimit", "2");
        });
        var client = limited.CreateClient();

        var statuses = new List<HttpStatusCode>();

        for (var attempt = 1; attempt <= 3; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/rides");
            request.Headers.Add("X-Forwarded-For", $"203.0.113.{attempt}");
            using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
            statuses.Add(response.StatusCode);
        }

        statuses.ShouldBe([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests]);
    }

    [Fact]
    public async Task GetHealth_WhenTheLimitIsReached_ShouldStillAnswerOk()
    {
        using var limited = gatewayFactory.WithWebHostBuilder(builder =>
            builder.UseSetting("Gateway:RateLimiting:IpPermitLimit", "1"));
        var client = limited.CreateClient();

        for (var attempt = 0; attempt < 3; attempt++)
        {
            using var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }

    private static async Task<HttpResponseMessage> GetAsync(
        HttpClient client,
        string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/rides");
        request.Headers.Authorization = new("Bearer", token);

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
