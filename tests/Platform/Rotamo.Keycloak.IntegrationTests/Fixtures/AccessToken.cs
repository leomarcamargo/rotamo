using System.Text;
using System.Text.Json;

namespace Rotamo.Keycloak.IntegrationTests.Fixtures;

/// <summary>The claims of an access token that the tests assert. The signature is not checked here.</summary>
/// <param name="AuthorizedParty">The client that asked for the token (<c>azp</c>).</param>
/// <param name="Audiences">The audiences of the token (<c>aud</c>).</param>
/// <param name="Scopes">The scopes of the token (<c>scope</c>).</param>
/// <param name="Roles">The realm roles of the user (<c>realm_access.roles</c>), none for a service.</param>
public sealed record AccessToken(
    string AuthorizedParty,
    IReadOnlyList<string> Audiences,
    IReadOnlyList<string> Scopes,
    IReadOnlyList<string> Roles)
{
    public static AccessToken Parse(string jwt)
    {
        var payload = jwt.Split('.')[1].Replace('-', '+').Replace('_', '/');
        var padding = (4 - payload.Length % 4) % 4;
        var padded = payload.PadRight(payload.Length + padding, '=');

        using var document = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(padded)));
        var claims = document.RootElement;

        var authorizedParty = claims.GetProperty("azp").GetString()!;
        var audiences = ReadStrings(claims, "aud");
        var scopes = ReadStrings(claims, "scope");

        var roles = claims.TryGetProperty("realm_access", out var realmAccess)
            ? ReadStrings(realmAccess, "roles")
            : [];

        return new AccessToken(authorizedParty, audiences, scopes, roles);
    }

    // "aud" is a string when there is one audience and an array when there are several; "scope" is one string with
    // the values separated by spaces. A missing claim is an empty list.
    private static List<string> ReadStrings(
        JsonElement claims,
        string name)
    {
        var found = claims.TryGetProperty(name, out var claim);
        if (!found)
            return [];

        var isArray = claim.ValueKind == JsonValueKind.Array;
        if (isArray)
            return claim.EnumerateArray().Select(item => item.GetString()!).ToList();

        var text = claim.GetString() ?? string.Empty;
        return text.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
    }
}
