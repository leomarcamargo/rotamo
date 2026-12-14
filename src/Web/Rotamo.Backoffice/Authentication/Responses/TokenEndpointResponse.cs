using System.Text.Json.Serialization;

namespace Rotamo.Backoffice.Authentication.Responses;

/// <summary>What the token endpoint of Keycloak answers to a refresh.</summary>
public sealed class TokenEndpointResponse
{
    /// <summary>Gets or sets the new access token.</summary>
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>Gets or sets the new refresh token.</summary>
    [JsonPropertyName("refresh_token")]
    public string RefreshToken { get; set; } = string.Empty;

    /// <summary>Gets or sets the new ID token, which Keycloak sends with a refresh when the scope has <c>openid</c>.</summary>
    [JsonPropertyName("id_token")]
    public string? IdToken { get; set; }

    /// <summary>Gets or sets how many seconds the access token lasts.</summary>
    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; set; }

    /// <summary>Gets or sets how many seconds the refresh token lasts.</summary>
    [JsonPropertyName("refresh_expires_in")]
    public int RefreshExpiresIn { get; set; }
}
