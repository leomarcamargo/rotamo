using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Rotamo.BuildingBlocks.Tests.Fakes;
using Rotamo.Infrastructure.CrossCutting.Security.Options;
using Rotamo.Infrastructure.CrossCutting.Security.Services;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.Security;

public sealed class ClientCredentialsTokenProviderTests
{
    private const string Scope = "rotamo-fleet-api fleet.reservations.write";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetAccessToken_ShouldPostTheClientCredentialsAndTheScope()
    {
        var (provider, handler, _) = Create();

        await provider.GetAccessTokenAsync(Scope, Cancellation);

        handler.LastForm["grant_type"].ShouldBe("client_credentials");
        handler.LastForm["client_id"].ShouldBe("rotamo-rides");
        handler.LastForm["client_secret"].ShouldBe("secret");
        handler.LastForm["scope"].ShouldBe(Scope);
    }

    [Fact]
    public async Task GetAccessToken_WhenTheTokenIsStillValid_ShouldUseTheCache()
    {
        var (provider, handler, clock) = Create();

        var first = await provider.GetAccessTokenAsync(Scope, Cancellation);
        clock.Advance(TimeSpan.FromSeconds(200));
        var second = await provider.GetAccessTokenAsync(Scope, Cancellation);

        second.ShouldBe(first);
        handler.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task GetAccessToken_WhenTheTokenIsCloseToExpiry_ShouldRequestANewOne()
    {
        var (provider, handler, clock) = Create();

        var first = await provider.GetAccessTokenAsync(Scope, Cancellation);
        // 300 s lifetime minus the 30 s skew: at 271 s the cached token is replaced.
        clock.Advance(TimeSpan.FromSeconds(271));
        var second = await provider.GetAccessTokenAsync(Scope, Cancellation);

        second.ShouldNotBe(first);
        handler.Calls.ShouldBe(2);
    }

    [Fact]
    public async Task GetAccessToken_WhenTheScopeDiffers_ShouldKeepOneTokenPerScope()
    {
        var (provider, handler, _) = Create();

        var write = await provider.GetAccessTokenAsync(Scope, Cancellation);
        var read = await provider.GetAccessTokenAsync("rotamo-fleet-api fleet.telemetry.read", Cancellation);
        var writeAgain = await provider.GetAccessTokenAsync(Scope, Cancellation);

        read.ShouldNotBe(write);
        writeAgain.ShouldBe(write);
        handler.Calls.ShouldBe(2);
    }

    [Fact]
    public async Task GetAccessToken_WhenManyCallsAskAtOnce_ShouldRequestOneToken()
    {
        var (provider, handler, _) = Create();

        var tokens = await Task.WhenAll(
            Enumerable.Range(0, 20).Select(_ => provider.GetAccessTokenAsync(Scope, Cancellation).AsTask()));

        tokens.Distinct().Count().ShouldBe(1);
        handler.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task GetAccessToken_WhenTheEndpointFails_ShouldThrow()
    {
        var (provider, handler, _) = Create();
        handler.StatusCode = System.Net.HttpStatusCode.BadRequest;

        await Should.ThrowAsync<HttpRequestException>(async () => await provider.GetAccessTokenAsync(Scope, Cancellation));
    }

    private static (ClientCredentialsTokenProvider Provider, StubTokenEndpointHandler Handler, FakeTimeProvider Clock) Create()
    {
        var handler = new StubTokenEndpointHandler();
        var services = new ServiceCollection();
        services.AddHttpClient(ClientCredentialsTokenProvider.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        var httpClientFactory = services.BuildServiceProvider().GetRequiredService<IHttpClientFactory>();
        var options = Microsoft.Extensions.Options.Options.Create(new ClientCredentialsOptions
        {
            TokenEndpoint = "http://keycloak.test/token",
            ClientId = "rotamo-rides",
            ClientSecret = "secret",
        });
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);

        return (new ClientCredentialsTokenProvider(httpClientFactory, options, clock), handler, clock);
    }
}
