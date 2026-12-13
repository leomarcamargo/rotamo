namespace Rotamo.Infrastructure.CrossCutting.Security.Constants;

/// <summary>The claim types read from the access token. The names are kept as the token carries them.</summary>
public static class SecurityClaimTypes
{
    public const string Subject = "sub";
    public const string Name = "name";
    public const string Email = "email";
    public const string AuthorizedParty = "azp";
    public const string Scope = "scope";
    public const string Role = "role";
    public const string RealmAccess = "realm_access";
}
