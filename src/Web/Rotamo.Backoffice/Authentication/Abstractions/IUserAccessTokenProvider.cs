using Rotamo.Backoffice.Authentication.Exceptions;

namespace Rotamo.Backoffice.Authentication.Abstractions;

/// <summary>Gives the access token of a session, renewing it shortly before it expires.</summary>
public interface IUserAccessTokenProvider
{
    /// <summary>Gets an access token that is valid now.</summary>
    /// <param name="sessionKey">The key of the session.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The access token.</returns>
    /// <exception cref="SessionExpiredException">The session is unknown or its refresh token was refused.</exception>
    ValueTask<string> GetAccessTokenAsync(
        string sessionKey,
        CancellationToken cancellationToken);
}
