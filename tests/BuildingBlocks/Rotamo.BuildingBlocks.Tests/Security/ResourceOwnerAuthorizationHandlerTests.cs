using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Handlers;
using Rotamo.Infrastructure.CrossCutting.Security.Requirements;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.Security;

public sealed class ResourceOwnerAuthorizationHandlerTests
{
    [Fact]
    public async Task Handle_WhenTheUserOwnsTheResource_ShouldSucceed()
    {
        var ownerId = Guid.NewGuid();

        (await HandleAsync(ownerId, ownerId.ToString())).ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_WhenAnotherUserOwnsTheResource_ShouldFail()
    {
        (await HandleAsync(Guid.NewGuid(), Guid.NewGuid().ToString())).ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_WhenTheUserIsAnAdministrator_ShouldSucceed()
    {
        (await HandleAsync(Guid.NewGuid(), Guid.NewGuid().ToString(), Roles.Admin)).ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_WhenTheSubjectIsNotAGuidAndTheOwnerIsEmpty_ShouldFail()
    {
        (await HandleAsync(Guid.Empty, "not-a-guid")).ShouldBeFalse();
    }

    private static async Task<bool> HandleAsync(
        Guid ownerId,
        string subject,
        params string[] roles)
    {
        var claims = new List<Claim> { new(SecurityClaimTypes.Subject, subject) };
        claims.AddRange(roles.Select(role => new Claim(SecurityClaimTypes.Role, role)));
        var identity = new ClaimsIdentity(claims, "test", SecurityClaimTypes.Subject, SecurityClaimTypes.Role);
        var requirement = new ResourceOwnerRequirement();
        var context = new AuthorizationHandlerContext([requirement], new ClaimsPrincipal(identity), ownerId);

        await new ResourceOwnerAuthorizationHandler().HandleAsync(context);

        return context.HasSucceeded;
    }
}
