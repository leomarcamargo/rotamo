using Microsoft.AspNetCore.Authorization;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;
using Rotamo.Infrastructure.CrossCutting.Security.Requirements;

namespace Rotamo.Infrastructure.CrossCutting.Security.Handlers;

/// <summary>Succeeds when the token subject is the owner id of the resource, or the user is an administrator.</summary>
public sealed class ResourceOwnerAuthorizationHandler : AuthorizationHandler<ResourceOwnerRequirement, Guid>
{
    /// <inheritdoc />
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ResourceOwnerRequirement requirement,
        Guid ownerId)
    {
        var subjectId = context.User.GetSubjectId();
        var isOwner = subjectId != Guid.Empty && subjectId == ownerId;

        if (isOwner || context.User.IsInRole(Roles.Admin))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
