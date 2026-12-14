using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Rotamo.Backoffice.Authentication.Constants;
using Rotamo.Backoffice.Authentication.Exceptions;
using Rotamo.Backoffice.Authentication.Handlers;
using Rotamo.Backoffice.Authentication.Models;
using Rotamo.Backoffice.Authentication.Options;
using Rotamo.Backoffice.Authentication.Services;
using Rotamo.Backoffice.UnitTests.Fakes;
using Shouldly;

namespace Rotamo.Backoffice.UnitTests.Authentication;

public sealed class UserTokenHandlerTests : IDisposable
{
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero));
    private readonly UserTokenStore _store;
    private readonly RecordingHttpMessageHandler _inner = new();
    private readonly HttpClient _client;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public UserTokenHandlerTests()
    {
        _store = new UserTokenStore(_timeProvider);
        var provider = new UserAccessTokenProvider(
            _store,
            new FakeTokenRefresher { TimeProvider = _timeProvider },
            Microsoft.Extensions.Options.Options.Create(new BackofficeAuthenticationOptions()),
            _timeProvider);

        _client = new HttpClient(new UserTokenHandler(provider) { InnerHandler = _inner }) { BaseAddress = new Uri("http://fleet") };
    }

    public void Dispose()
    {
        _client.Dispose();
        _inner.Dispose();
    }

    [Fact]
    public async Task Send_WhenTheRequestCarriesASession_ShouldSendItsAccessTokenAsBearer()
    {
        var now = _timeProvider.GetUtcNow();
        _store.Save("s", new UserTokens("the-token", "refresh", now.AddMinutes(5), now.AddMinutes(30)));
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/v1/vehicles");
        request.Options.Set(SessionRequestOptions.SessionKey, "s");

        await _client.SendAsync(request, Cancellation);

        _inner.Authorizations.ShouldHaveSingleItem().ShouldBe(new AuthenticationHeaderValue("Bearer", "the-token"));
    }

    [Fact]
    public async Task Send_WhenTheRequestHasNoSession_ShouldThrowAndSendNothing()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/v1/vehicles");

        await Should.ThrowAsync<SessionExpiredException>(() => _client.SendAsync(request, Cancellation));

        _inner.Authorizations.ShouldBeEmpty();
    }

    [Fact]
    public async Task Send_WhenTheSessionIsUnknown_ShouldThrowAndSendNothing()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/v1/vehicles");
        request.Options.Set(SessionRequestOptions.SessionKey, "missing");

        await Should.ThrowAsync<SessionExpiredException>(() => _client.SendAsync(request, Cancellation));

        _inner.Authorizations.ShouldBeEmpty();
    }
}
