using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;

namespace Rotamo.Security.TestSupport.Tokens;

/// <summary>Issues signed access tokens that look like the ones of Keycloak, for tests that run without it.</summary>
public static class TestTokenIssuer
{
    /// <summary>The issuer of the test tokens.</summary>
    public const string Issuer = "http://localhost:18080/realms/rotamo";

    /// <summary>A discovery address that is never called: the tests validate against <see cref="SigningKey"/>.</summary>
    public const string MetadataAddress = "http://keycloak.test/realms/rotamo/.well-known/openid-configuration";

    /// <summary>The key that signs the test tokens and that the API trusts in the tests.</summary>
    public static SymmetricSecurityKey SigningKey { get; } =
        new(Encoding.UTF8.GetBytes("rotamo-test-signing-key-with-at-least-32-bytes"));

    /// <summary>Issues the token of a user.</summary>
    /// <param name="subject">The user id, in the <c>sub</c> claim.</param>
    /// <param name="audience">The audience of the API the token is for.</param>
    /// <param name="roles">The realm roles of the user.</param>
    /// <returns>The access token.</returns>
    public static string ForUser(
        Guid subject,
        string audience,
        params string[] roles) =>
        ForSubject(subject.ToString(), audience, roles);

    /// <summary>Issues the token of a user with the profile claims that Keycloak adds.</summary>
    /// <param name="subject">The user id, in the <c>sub</c> claim.</param>
    /// <param name="audience">The audience of the API the token is for.</param>
    /// <param name="name">The display name, in the <c>name</c> claim.</param>
    /// <param name="email">The e-mail address, in the <c>email</c> claim.</param>
    /// <param name="roles">The realm roles of the user.</param>
    /// <returns>The access token.</returns>
    public static string ForProfile(
        Guid subject,
        string audience,
        string name,
        string email,
        params string[] roles) =>
        Create(subject.ToString(), audience, "rotamo-backoffice", scopes: [], roles, name, email);

    /// <summary>Issues the token of a user whose subject is any text, for tests of a malformed <c>sub</c>.</summary>
    /// <param name="subject">The <c>sub</c> claim.</param>
    /// <param name="audience">The audience of the API the token is for.</param>
    /// <param name="roles">The realm roles of the user.</param>
    /// <returns>The access token.</returns>
    public static string ForSubject(
        string subject,
        string audience,
        params string[] roles) =>
        Create(subject, audience, "rotamo-backoffice", scopes: [], roles);

    /// <summary>Issues the token of a service that called the token endpoint with client credentials.</summary>
    /// <param name="clientId">The client id, in the <c>azp</c> claim.</param>
    /// <param name="audience">The audience of the API the token is for.</param>
    /// <param name="scopes">The permission scopes of the token.</param>
    /// <returns>The access token.</returns>
    public static string ForService(
        string clientId,
        string audience,
        params string[] scopes) =>
        Create($"service-account-{clientId}", audience, clientId, scopes, roles: []);

    private static string Create(
        string subject,
        string audience,
        string authorizedParty,
        string[] scopes,
        string[] roles,
        string? name = null,
        string? email = null)
    {
        var claims = new Dictionary<string, object>
        {
            [SecurityClaimTypes.Subject] = subject,
            [SecurityClaimTypes.AuthorizedParty] = authorizedParty,
            [SecurityClaimTypes.Scope] = string.Join(' ', scopes),
            [SecurityClaimTypes.RealmAccess] = new Dictionary<string, object> { ["roles"] = roles },
        };

        if (name is not null)
            claims[SecurityClaimTypes.Name] = name;

        if (email is not null)
            claims[SecurityClaimTypes.Email] = email;

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = audience,
            Expires = TimeProvider.System.GetUtcNow().UtcDateTime.AddMinutes(10),
            Claims = claims,
            SigningCredentials = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256),
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
