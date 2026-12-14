using System.Diagnostics.CodeAnalysis;
using Rotamo.Backoffice.Authentication.Models;

namespace Rotamo.Backoffice.Authentication.Abstractions;

/// <summary>Keeps the tokens of the signed-in operators on the server, by the key of their session.</summary>
public interface IUserTokenStore
{
    /// <summary>Keeps the tokens of a session, replacing the previous ones.</summary>
    /// <param name="sessionKey">The key of the session.</param>
    /// <param name="tokens">The tokens.</param>
    void Save(
        string sessionKey,
        UserTokens tokens);

    /// <summary>Reads the tokens of a session.</summary>
    /// <param name="sessionKey">The key of the session.</param>
    /// <param name="tokens">The tokens, when the session is known.</param>
    /// <returns><see langword="true"/> when the session is known.</returns>
    bool TryGet(
        string sessionKey,
        [NotNullWhen(true)] out UserTokens? tokens);

    /// <summary>Forgets a session.</summary>
    /// <param name="sessionKey">The key of the session.</param>
    void Remove(string sessionKey);
}
