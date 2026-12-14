using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using Rotamo.Backoffice.Authentication.Abstractions;
using Rotamo.Backoffice.Authentication.Exceptions;
using Rotamo.Backoffice.Authentication.Models;
using Rotamo.Backoffice.Authentication.Options;
using Rotamo.Backoffice.Authentication.Responses;

namespace Rotamo.Backoffice.Authentication.Services;

/// <summary>The <see cref="ITokenRefresher"/> over the token endpoint of Keycloak, with the secret of the back office.</summary>
/// <param name="httpClientFactory">Creates the client that reaches Keycloak, so its connections are renewed over time.</param>
/// <param name="options">The client id, the secret and the token endpoint.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class KeycloakTokenRefresher(
    IHttpClientFactory httpClientFactory,
    IOptions<OidcClientOptions> options,
    TimeProvider timeProvider) : ITokenRefresher
{
    /// <summary>The name of the HTTP client that reaches Keycloak.</summary>
    public const string HttpClientName = "keycloak";

    /// <inheritdoc />
    public async Task<UserTokens> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(refreshToken);

        var oidc = options.Value;
        using var request = new HttpRequestMessage(HttpMethod.Post, oidc.TokenEndpoint)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = oidc.ClientId,
                ["client_secret"] = oidc.ClientSecret,
                ["refresh_token"] = refreshToken,
            }),
        };

        var httpClient = httpClientFactory.CreateClient(HttpClientName);
        using var response = await httpClient.SendAsync(request, cancellationToken);

        // Keycloak answers 400 (invalid_grant) to a refresh token that expired, was used or belongs to a closed session.
        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized)
            throw new SessionExpiredException();

        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<TokenEndpointResponse>(cancellationToken)
            ?? throw new HttpRequestException("Keycloak answered the refresh without tokens");

        var now = timeProvider.GetUtcNow();
        return new UserTokens(
            body.AccessToken,
            body.RefreshToken,
            now.AddSeconds(body.ExpiresIn),
            now.AddSeconds(body.RefreshExpiresIn),
            body.IdToken ?? string.Empty);
    }
}
