using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Rotamo.Backoffice.Authentication.Abstractions;
using Rotamo.Backoffice.Authentication.Models;

namespace Rotamo.Backoffice.Authentication.Services;

/// <summary>
/// The <see cref="IUserTokenStore"/> in memory. A restart forgets every session, and the cookie of an operator without
/// tokens is refused, so the operator signs in again. Sessions past their refresh token are dropped when another is kept.
/// </summary>
/// <param name="timeProvider">The clock.</param>
public sealed class UserTokenStore(TimeProvider timeProvider) : IUserTokenStore
{
    private readonly ConcurrentDictionary<string, UserTokens> _sessions = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public void Save(
        string sessionKey,
        UserTokens tokens)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionKey);
        ArgumentNullException.ThrowIfNull(tokens);

        _sessions[sessionKey] = tokens;
        RemoveExpired();
    }

    /// <inheritdoc />
    public bool TryGet(
        string sessionKey,
        [NotNullWhen(true)] out UserTokens? tokens)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionKey);

        return _sessions.TryGetValue(sessionKey, out tokens);
    }

    /// <inheritdoc />
    public void Remove(string sessionKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionKey);

        _sessions.TryRemove(sessionKey, out _);
    }

    private void RemoveExpired()
    {
        var now = timeProvider.GetUtcNow();

        foreach (var (key, tokens) in _sessions)
        {
            if (tokens.RefreshTokenExpiresAt <= now)
                _sessions.TryRemove(key, out _);
        }
    }
}
