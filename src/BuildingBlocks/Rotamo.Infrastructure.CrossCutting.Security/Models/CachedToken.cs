namespace Rotamo.Infrastructure.CrossCutting.Security.Models;

/// <summary>An access token kept until it is close to expiry.</summary>
/// <param name="Value">The access token.</param>
/// <param name="ExpiresAt">When the token stops being valid.</param>
internal sealed record CachedToken(
    string Value,
    DateTimeOffset ExpiresAt);
