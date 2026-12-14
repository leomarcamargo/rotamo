namespace Rotamo.Backoffice.Authentication.Models;

/// <summary>The tokens the back office holds for one signed-in operator. They never reach the browser.</summary>
/// <param name="AccessToken">The access token sent to the APIs.</param>
/// <param name="RefreshToken">The token that gets a new access token.</param>
/// <param name="AccessTokenExpiresAt">When the access token stops working.</param>
/// <param name="RefreshTokenExpiresAt">When the refresh token stops working, which ends the session.</param>
/// <param name="IdToken">
/// The ID token of the sign-in. Keycloak asks for it when the operator signs out, to know which session to end.
/// </param>
public sealed record UserTokens(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset AccessTokenExpiresAt,
    DateTimeOffset RefreshTokenExpiresAt,
    string IdToken = "");
