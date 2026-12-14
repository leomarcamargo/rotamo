using Rotamo.Backoffice.Authentication.Abstractions;
using Rotamo.Backoffice.Authentication.Exceptions;
using Rotamo.Backoffice.Authentication.Models;

namespace Rotamo.Backoffice.UnitTests.Fakes;

/// <summary>Stands in for Keycloak: counts the refreshes and answers with the next tokens, or refuses the refresh token.</summary>
public sealed class FakeTokenRefresher : ITokenRefresher
{
    private int _calls;

    /// <summary>Gets how many times a refresh was asked for.</summary>
    public int Calls => _calls;

    /// <summary>Gets or sets whether the identity provider refuses the refresh token.</summary>
    public bool Refuses { get; set; }

    /// <summary>Gets or sets how long a call takes, so concurrent callers overlap.</summary>
    public TimeSpan Delay { get; set; } = TimeSpan.Zero;

    /// <summary>Gets or sets the lifetime of the tokens it hands out.</summary>
    public TimeSpan Lifetime { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>Gets or sets the clock used to date the tokens.</summary>
    public required TimeProvider TimeProvider { get; init; }

    public async Task<UserTokens> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        var call = Interlocked.Increment(ref _calls);

        if (Delay > TimeSpan.Zero)
            await Task.Delay(Delay, cancellationToken);

        if (Refuses)
            throw new SessionExpiredException();

        var now = TimeProvider.GetUtcNow();
        return new UserTokens($"access-{call}", $"refresh-{call}", now.Add(Lifetime), now.AddMinutes(30));
    }
}
