using Microsoft.Extensions.Time.Testing;
using Rotamo.Backoffice.Authentication.Models;
using Rotamo.Backoffice.Authentication.Services;
using Shouldly;

namespace Rotamo.Backoffice.UnitTests.Authentication;

public sealed class UserTokenStoreTests
{
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero));

    [Fact]
    public void TryGet_WhenTheSessionWasSaved_ShouldReturnItsTokens()
    {
        var store = new UserTokenStore(_timeProvider);
        var tokens = NewTokens();
        store.Save("a", tokens);

        store.TryGet("a", out var read).ShouldBeTrue();

        read.ShouldBe(tokens);
    }

    [Fact]
    public void TryGet_WhenTheSessionIsUnknown_ShouldReturnFalse()
    {
        var store = new UserTokenStore(_timeProvider);

        store.TryGet("missing", out _).ShouldBeFalse();
    }

    [Fact]
    public void Save_WhenTheSessionExists_ShouldReplaceItsTokens()
    {
        var store = new UserTokenStore(_timeProvider);
        store.Save("a", NewTokens("first"));
        var second = NewTokens("second");

        store.Save("a", second);

        store.TryGet("a", out var read).ShouldBeTrue();
        read!.AccessToken.ShouldBe("second");
    }

    [Fact]
    public void Remove_ShouldForgetTheSession()
    {
        var store = new UserTokenStore(_timeProvider);
        store.Save("a", NewTokens());

        store.Remove("a");

        store.TryGet("a", out _).ShouldBeFalse();
    }

    [Fact]
    public void Save_WhenAnotherSessionExpired_ShouldDropIt()
    {
        var store = new UserTokenStore(_timeProvider);
        store.Save("old", NewTokens(refreshLifetime: TimeSpan.FromMinutes(1)));
        _timeProvider.Advance(TimeSpan.FromMinutes(2));

        store.Save("new", NewTokens());

        store.TryGet("old", out _).ShouldBeFalse();
        store.TryGet("new", out _).ShouldBeTrue();
    }

    private UserTokens NewTokens(
        string accessToken = "access",
        TimeSpan? refreshLifetime = null)
    {
        var now = _timeProvider.GetUtcNow();
        return new UserTokens(accessToken, "refresh", now.AddMinutes(5), now.Add(refreshLifetime ?? TimeSpan.FromMinutes(30)));
    }
}
