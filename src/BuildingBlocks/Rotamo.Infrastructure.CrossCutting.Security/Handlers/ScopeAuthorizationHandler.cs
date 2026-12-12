using Microsoft.AspNetCore.Authorization;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Requirements;

namespace Rotamo.Infrastructure.CrossCutting.Security.Handlers;

/// <summary>Succeeds when the token carries the scope and comes from an allowed client.</summary>
public sealed class ScopeAuthorizationHandler : AuthorizationHandler<ScopeRequirement>
{
    /// <inheritdoc />
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ScopeRequirement requirement)
    {
        var scopeClaim = context.User.FindFirst(SecurityClaimTypes.Scope)?.Value ?? string.Empty;
        var scopes = scopeClaim.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var hasScope = scopes.Contains(requirement.Scope, StringComparer.Ordinal);

        var client = context.User.FindFirst(SecurityClaimTypes.AuthorizedParty)?.Value;
        var clientAllowed = requirement.AllowedClients.Count == 0 ||
            (client is not null && requirement.AllowedClients.Contains(client, StringComparer.Ordinal));

        if (hasScope && clientAllowed)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
