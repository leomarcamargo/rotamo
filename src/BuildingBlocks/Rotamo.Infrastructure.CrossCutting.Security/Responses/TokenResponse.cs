using System.Text.Json.Serialization;

namespace Rotamo.Infrastructure.CrossCutting.Security.Responses;

/// <summary>The part of the token endpoint response the service uses.</summary>
internal sealed class TokenResponse
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; init; } = string.Empty;

    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; init; }
}
