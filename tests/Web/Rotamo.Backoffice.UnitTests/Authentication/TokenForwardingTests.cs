using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Rotamo.Backoffice.ApiClients.Abstractions;
using Rotamo.Backoffice.ApiClients.Extensions;
using Rotamo.Backoffice.Authentication.Abstractions;
using Rotamo.Backoffice.Authentication.Constants;
using Rotamo.Backoffice.Authentication.Exceptions;
using Rotamo.Backoffice.Authentication.Handlers;
using Rotamo.Backoffice.Authentication.Models;
using Rotamo.Backoffice.Authentication.Options;
using Rotamo.Backoffice.Authentication.Services;
using Rotamo.Backoffice.UnitTests.Fakes;
using Shouldly;

namespace Rotamo.Backoffice.UnitTests.Authentication;

/// <summary>
/// The risk of the story: in interactive Blazor Server the calls to the APIs run inside a circuit, outside the HTTP request
/// of the sign-in, and the handlers of <c>IHttpClientFactory</c> live in another scope. These tests run the real pieces
/// (circuit handler, scoped session, typed clients, token handler, token provider) in one container per circuit.
/// </summary>
public sealed class TokenForwardingTests : IDisposable
{
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero));
    private readonly RecordingHttpMessageHandler _api = new();
    private readonly FakeTokenRefresher _refresher;
    private readonly UserTokenStore _store;
    private readonly ServiceProvider _services;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public TokenForwardingTests()
    {
        _store = new UserTokenStore(_timeProvider);
        _refresher = new FakeTokenRefresher { TimeProvider = _timeProvider };

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(_timeProvider);
        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(new BackofficeAuthenticationOptions()));
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddSingleton<IUserTokenStore>(_store);
        services.AddSingleton<ITokenRefresher>(_refresher);
        services.AddSingleton<IUserAccessTokenProvider, UserAccessTokenProvider>();
        services.AddScoped<ICurrentUserSession, CurrentUserSession>();
        services.AddTransient<UserTokenHandler>();
        services.AddBackofficeApiClients();

        // The last hop is the fake API, so the test sees what would go out on the wire.
        services.ConfigureHttpClientDefaults(http => http.ConfigurePrimaryHttpMessageHandler(() => _api));
        _services = services.BuildServiceProvider();
    }

    public void Dispose()
    {
        _services.Dispose();
        _api.Dispose();
    }

    [Fact]
    public async Task ApiCall_WhenTheCircuitBelongsToAnOperator_ShouldSendTheTokenOfThatOperator()
    {
        Save("session-a", "token-a");
        await using var circuit = await OpenCircuitAsync("session-a");

        await circuit.ServiceProvider.GetRequiredService<IFleetApiClient>()
            .ListVehiclesAsync(null, 1, 20, Cancellation);

        _api.Authorizations.ShouldHaveSingleItem().ShouldBe(new AuthenticationHeaderValue("Bearer", "token-a"));
    }

    [Fact]
    public async Task ApiCall_WhenTwoOperatorsHaveCircuitsAtTheSameTime_ShouldKeepTheirTokensApart()
    {
        Save("session-a", "token-a");
        Save("session-b", "token-b");
        await using var circuitA = await OpenCircuitAsync("session-a");
        await using var circuitB = await OpenCircuitAsync("session-b");

        await Task.WhenAll(
            circuitA.ServiceProvider.GetRequiredService<IAccountsApiClient>().ListAccountsAsync(null, 1, 20, Cancellation),
            circuitB.ServiceProvider.GetRequiredService<IFleetApiClient>().ListVehiclesAsync(null, 1, 20, Cancellation),
            circuitA.ServiceProvider.GetRequiredService<IFleetApiClient>().ListVehiclesAsync(null, 1, 20, Cancellation));

        _api.Authorizations.Select(header => header?.Parameter)
            .OrderBy(token => token, StringComparer.Ordinal)
            .ShouldBe(["token-a", "token-a", "token-b"]);
    }

    [Fact]
    public async Task ApiCall_WhenTheTokenExpiredWhileTheCircuitStayedOpen_ShouldSendTheRefreshedToken()
    {
        Save("session-a", "token-a");
        await using var circuit = await OpenCircuitAsync("session-a");
        _timeProvider.Advance(TimeSpan.FromMinutes(10));

        await circuit.ServiceProvider.GetRequiredService<IFleetApiClient>()
            .ListVehiclesAsync(null, 1, 20, Cancellation);

        _refresher.Calls.ShouldBe(1);
        _api.Authorizations.ShouldHaveSingleItem().ShouldBe(new AuthenticationHeaderValue("Bearer", "access-1"));
    }

    [Fact]
    public async Task ApiCall_WhenTheRefreshTokenIsRefused_ShouldFailWithoutCallingTheApi()
    {
        Save("session-a", "token-a");
        await using var circuit = await OpenCircuitAsync("session-a");
        _timeProvider.Advance(TimeSpan.FromMinutes(10));
        _refresher.Refuses = true;

        await Should.ThrowAsync<SessionExpiredException>(() => circuit.ServiceProvider.GetRequiredService<IFleetApiClient>()
            .ListVehiclesAsync(null, 1, 20, Cancellation));

        _api.Authorizations.ShouldBeEmpty();
    }

    [Fact]
    public async Task ApiCall_WhenTheCircuitHasNoOperator_ShouldFailWithoutCallingTheApi()
    {
        await using var circuit = await OpenCircuitAsync(sessionKey: null);

        await Should.ThrowAsync<SessionExpiredException>(() => circuit.ServiceProvider.GetRequiredService<IFleetApiClient>()
            .ListVehiclesAsync(null, 1, 20, Cancellation));

        _api.Authorizations.ShouldBeEmpty();
    }

    [Fact]
    public async Task ApiCall_ShouldCarryACorrelationId()
    {
        Save("session-a", "token-a");
        await using var circuit = await OpenCircuitAsync("session-a");

        await circuit.ServiceProvider.GetRequiredService<IFleetApiClient>()
            .ListVehiclesAsync(null, 1, 20, Cancellation);

        _api.LastCorrelationId.ShouldNotBeNullOrWhiteSpace();
    }

    // What the framework does when a circuit opens: it creates a scope, and the circuit handlers of that scope read the
    // principal that opened the circuit.
    private async Task<AsyncServiceScope> OpenCircuitAsync(string? sessionKey)
    {
        var claims = new List<Claim>();
        if (sessionKey is not null)
            claims.Add(new Claim(SessionClaimTypes.SessionKey, sessionKey));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "test"));

        var scope = _services.CreateAsyncScope();
        var handler = new UserSessionCircuitHandler(
            new FakeAuthenticationStateProvider(principal),
            scope.ServiceProvider.GetRequiredService<ICurrentUserSession>());

        await handler.OnCircuitOpenedAsync(null!, Cancellation);

        return scope;
    }

    private void Save(
        string sessionKey,
        string accessToken)
    {
        var now = _timeProvider.GetUtcNow();
        _store.Save(sessionKey, new UserTokens(accessToken, "refresh", now.AddMinutes(5), now.AddMinutes(30)));
    }
}
