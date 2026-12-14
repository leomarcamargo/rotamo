using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Rotamo.Backoffice.Authentication.Exceptions;
using Rotamo.Backoffice.Authentication.Models;
using Rotamo.Backoffice.Authentication.Options;
using Rotamo.Backoffice.Authentication.Services;
using Rotamo.Backoffice.UnitTests.Fakes;
using Shouldly;

namespace Rotamo.Backoffice.UnitTests.Authentication;

public sealed class UserAccessTokenProviderTests
{
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero));
    private readonly UserTokenStore _store;
    private readonly FakeTokenRefresher _refresher;
    private readonly UserAccessTokenProvider _provider;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public UserAccessTokenProviderTests()
    {
        _store = new UserTokenStore(_timeProvider);
        _refresher = new FakeTokenRefresher { TimeProvider = _timeProvider };
        _provider = new UserAccessTokenProvider(
            _store,
            _refresher,
            Microsoft.Extensions.Options.Options.Create(new BackofficeAuthenticationOptions { RefreshSkew = TimeSpan.FromSeconds(30) }),
            _timeProvider);
    }

    [Fact]
    public async Task GetAccessToken_WhenTheTokenIsValid_ShouldReturnItWithoutRefreshing()
    {
        Save(accessLifetime: TimeSpan.FromMinutes(5));

        var token = await _provider.GetAccessTokenAsync("s", Cancellation);

        token.ShouldBe("access");
        _refresher.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task GetAccessToken_WhenTheTokenIsAboutToExpire_ShouldRefreshAndKeepTheNewTokens()
    {
        Save(accessLifetime: TimeSpan.FromSeconds(10));

        var token = await _provider.GetAccessTokenAsync("s", Cancellation);

        token.ShouldBe("access-1");
        _store.TryGet("s", out var stored).ShouldBeTrue();
        stored!.RefreshToken.ShouldBe("refresh-1");
    }

    [Fact]
    public async Task GetAccessToken_WhenTheTokenExpiredWhileTheCircuitWasIdle_ShouldRefresh()
    {
        Save(accessLifetime: TimeSpan.FromMinutes(5));
        _timeProvider.Advance(TimeSpan.FromMinutes(10));

        var token = await _provider.GetAccessTokenAsync("s", Cancellation);

        token.ShouldBe("access-1");
    }

    [Fact]
    public async Task GetAccessToken_WhenSeveralCallsNeedARefreshAtOnce_ShouldRefreshOnlyOnce()
    {
        Save(accessLifetime: TimeSpan.FromSeconds(10));
        _refresher.Delay = TimeSpan.FromMilliseconds(100);

        var tokens = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => _provider.GetAccessTokenAsync("s", Cancellation).AsTask()));

        _refresher.Calls.ShouldBe(1);
        tokens.ShouldAllBe(token => token == "access-1");
    }

    [Fact]
    public async Task GetAccessToken_WhenTheRefreshTokenIsRefused_ShouldEndTheSession()
    {
        Save(accessLifetime: TimeSpan.FromSeconds(10));
        _refresher.Refuses = true;

        await Should.ThrowAsync<SessionExpiredException>(() => _provider.GetAccessTokenAsync("s", Cancellation).AsTask());

        _store.TryGet("s", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task GetAccessToken_WhenTheSessionIsUnknown_ShouldThrowSessionExpired()
    {
        await Should.ThrowAsync<SessionExpiredException>(() => _provider.GetAccessTokenAsync("missing", Cancellation).AsTask());
    }

    private void Save(TimeSpan accessLifetime)
    {
        var now = _timeProvider.GetUtcNow();
        _store.Save("s", new UserTokens("access", "refresh", now.Add(accessLifetime), now.AddMinutes(30)));
    }
}
