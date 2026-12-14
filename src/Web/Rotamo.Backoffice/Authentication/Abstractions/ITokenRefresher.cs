using Rotamo.Backoffice.Authentication.Exceptions;
using Rotamo.Backoffice.Authentication.Models;

namespace Rotamo.Backoffice.Authentication.Abstractions;

/// <summary>Gets a new access token with the refresh token of a session.</summary>
public interface ITokenRefresher
{
    /// <summary>Renews the tokens of a session.</summary>
    /// <param name="refreshToken">The refresh token.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The new tokens.</returns>
    /// <exception cref="SessionExpiredException">The identity provider refused the refresh token.</exception>
    Task<UserTokens> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken);
}
