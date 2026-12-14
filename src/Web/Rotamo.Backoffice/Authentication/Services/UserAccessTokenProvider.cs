using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using Rotamo.Backoffice.Authentication.Abstractions;
using Rotamo.Backoffice.Authentication.Exceptions;
using Rotamo.Backoffice.Authentication.Models;
using Rotamo.Backoffice.Authentication.Options;

namespace Rotamo.Backoffice.Authentication.Services;

/// <summary>
/// The <see cref="IUserAccessTokenProvider"/>. Several calls of one circuit can need a new token at the same moment, and
/// Keycloak lets a refresh token be used once, so one call per session renews it and the others wait and read the result.
/// </summary>
/// <param name="userTokenStore">The tokens of the sessions.</param>
/// <param name="tokenRefresher">Renews the tokens.</param>
/// <param name="options">The settings of the authentication.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class UserAccessTokenProvider(
    IUserTokenStore userTokenStore,
    ITokenRefresher tokenRefresher,
    IOptions<BackofficeAuthenticationOptions> options,
    TimeProvider timeProvider) : IUserAccessTokenProvider
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _gates = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public async ValueTask<string> GetAccessTokenAsync(
        string sessionKey,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionKey);

        var tokens = Read(sessionKey);
        var isExpiring = IsExpiring(tokens);
        if (!isExpiring)
            return tokens.AccessToken;

        var gate = _gates.GetOrAdd(sessionKey, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);

        try
        {
            // Another call may have renewed the token while this one waited.
            tokens = Read(sessionKey);
            isExpiring = IsExpiring(tokens);
            if (!isExpiring)
                return tokens.AccessToken;

            return await RefreshAsync(sessionKey, tokens, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<string> RefreshAsync(
        string sessionKey,
        UserTokens tokens,
        CancellationToken cancellationToken)
    {
        try
        {
            var refreshed = await tokenRefresher.RefreshAsync(tokens.RefreshToken, cancellationToken);
            // A refresh may come without a new ID token; the one of the sign-in is still the one to send at sign-out.
            var idToken = string.IsNullOrEmpty(refreshed.IdToken) ? tokens.IdToken : refreshed.IdToken;
            userTokenStore.Save(sessionKey, refreshed with { IdToken = idToken });

            return refreshed.AccessToken;
        }
        catch (SessionExpiredException)
        {
            // The refresh token is no longer valid, so the session is over.
            userTokenStore.Remove(sessionKey);
            _gates.TryRemove(sessionKey, out _);
            throw;
        }
    }

    private UserTokens Read(string sessionKey)
    {
        var isKnown = userTokenStore.TryGet(sessionKey, out var tokens);
        if (!isKnown)
            throw new SessionExpiredException();

        return tokens!;
    }

    private bool IsExpiring(UserTokens tokens) =>
        tokens.AccessTokenExpiresAt - options.Value.RefreshSkew <= timeProvider.GetUtcNow();
}
