using Microsoft.AspNetCore.Authorization;
using Rotamo.Infrastructure.CrossCutting.Security.Requirements;

namespace Rotamo.Infrastructure.CrossCutting.Security.Extensions;

/// <summary>Adds the scope policies of an API.</summary>
public static class AuthorizationOptionsExtensions
{
    /// <summary>Adds a policy named after the scope, for calls between services.</summary>
    /// <param name="options">The authorization options.</param>
    /// <param name="scope">The scope the token must carry. It is also the policy name.</param>
    /// <param name="allowedClients">The client ids accepted in <c>azp</c>. None accepts any client.</param>
    /// <returns>The same options, for chaining.</returns>
    public static AuthorizationOptions AddScopePolicy(
        this AuthorizationOptions options,
        string scope,
        params string[] allowedClients)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);

        options.AddPolicy(scope, policy => policy
            .RequireAuthenticatedUser()
            .AddRequirements(new ScopeRequirement(scope, allowedClients)));

        return options;
    }
}
