using Rotamo.Infrastructure.CrossCutting.Security.Constants;

namespace Rotamo.Security.TestSupport.Tokens;

/// <summary>
/// What a route asks of its caller (a realm role or a scope of a client) and the tokens that do and do not satisfy it. An
/// authorization matrix declares one per route.
/// </summary>
public sealed class RouteAccess
{
    private const string UnrelatedScope = "unrelated.scope";
    private const string TestClientId = "rotamo-test-client";
    private const string OtherClientId = "rotamo-other-client";

    private readonly string[] _roles;
    private readonly string? _scope;
    private readonly string[] _allowedClients;

    private RouteAccess(
        string audience,
        string[] roles,
        string? scope,
        string[] allowedClients)
    {
        Audience = audience;
        _roles = roles;
        _scope = scope;
        _allowedClients = allowedClients;
    }

    /// <summary>The audience of the API that owns the route.</summary>
    public string Audience { get; }

    /// <summary>Describes a route that a user with one of the realm roles may call.</summary>
    /// <param name="audience">The audience of the API.</param>
    /// <param name="roles">The roles that open the route; any of them is enough.</param>
    /// <returns>The requirement.</returns>
    public static RouteAccess ForRoles(
        string audience,
        params string[] roles) =>
        new(audience, roles, scope: null, allowedClients: []);

    /// <summary>Describes a route that a service may call with a scope, optionally only from some clients.</summary>
    /// <param name="audience">The audience of the API.</param>
    /// <param name="scope">The scope the route requires.</param>
    /// <param name="allowedClients">The clients allowed to hold the scope here; none means any client.</param>
    /// <returns>The requirement.</returns>
    public static RouteAccess ForScope(
        string audience,
        string scope,
        params string[] allowedClients) =>
        new(audience, [], scope, allowedClients);

    /// <summary>Issues a token that satisfies the route.</summary>
    /// <param name="audience">The audience of the token; the audience of the API when <see langword="null"/>.</param>
    /// <returns>The access token.</returns>
    public string AllowedToken(string? audience = null)
    {
        var tokenAudience = audience ?? Audience;

        if (_scope is null)
            return TestTokenIssuer.ForUser(Guid.CreateVersion7(), tokenAudience, _roles[0]);

        var clientId = _allowedClients.FirstOrDefault() ?? TestClientId;
        return TestTokenIssuer.ForService(clientId, tokenAudience, _scope);
    }

    /// <summary>
    /// Issues the tokens that are valid for the API but must be refused with 403: no role or scope, a user in place of a
    /// service, and a client that does not own the scope.
    /// </summary>
    /// <returns>The access tokens.</returns>
    public IReadOnlyList<string> DeniedTokens()
    {
        if (_scope is null)
        {
            var otherRole = _roles.Contains(Roles.Account) ? Roles.FleetOperator : Roles.Account;

            return
            [
                TestTokenIssuer.ForUser(Guid.CreateVersion7(), Audience),
                TestTokenIssuer.ForUser(Guid.CreateVersion7(), Audience, otherRole),
                TestTokenIssuer.ForService(TestClientId, Audience, UnrelatedScope),
            ];
        }

        var clientId = _allowedClients.FirstOrDefault() ?? TestClientId;
        var tokens = new List<string>
        {
            TestTokenIssuer.ForService(clientId, Audience, UnrelatedScope),
            TestTokenIssuer.ForUser(Guid.CreateVersion7(), Audience, Roles.Admin),
        };

        if (_allowedClients.Length > 0)
            tokens.Add(TestTokenIssuer.ForService(OtherClientId, Audience, _scope));

        return tokens;
    }
}
