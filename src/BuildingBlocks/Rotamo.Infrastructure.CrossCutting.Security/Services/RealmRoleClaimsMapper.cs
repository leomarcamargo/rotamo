using System.Security.Claims;
using System.Text.Json;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;

namespace Rotamo.Infrastructure.CrossCutting.Security.Services;

/// <summary>Copies the roles of the <c>realm_access</c> claim, where Keycloak puts them, to role claims.</summary>
public static class RealmRoleClaimsMapper
{
    /// <summary>Adds one role claim per realm role to the identity of the principal.</summary>
    /// <param name="principal">The validated principal. A principal without an identity is left as it is.</param>
    public static void Map(ClaimsPrincipal? principal)
    {
        if (principal?.Identity is not ClaimsIdentity identity)
            return;

        var realmAccess = identity.FindFirst(SecurityClaimTypes.RealmAccess)?.Value;
        if (string.IsNullOrWhiteSpace(realmAccess))
            return;

        foreach (var role in ReadRoles(realmAccess))
            identity.AddClaim(new Claim(SecurityClaimTypes.Role, role));
    }

    private static List<string> ReadRoles(string realmAccess)
    {
        try
        {
            using var document = JsonDocument.Parse(realmAccess);
            if (!document.RootElement.TryGetProperty("roles", out var roles) || roles.ValueKind != JsonValueKind.Array)
                return [];

            return roles.EnumerateArray()
                .Where(role => role.ValueKind == JsonValueKind.String)
                .Select(role => role.GetString()!)
                .ToList();
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
