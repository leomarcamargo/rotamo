using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Handlers;
using Rotamo.Infrastructure.CrossCutting.Security.Requirements;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.Security;

public sealed class ScopeAuthorizationHandlerTests
{
    [Fact]
    public async Task Handle_WhenTheTokenHasTheScope_ShouldSucceed()
    {
        var succeeded = await HandleAsync(
            new ScopeRequirement(Scopes.FleetReservationsWrite, []),
            scope: "rotamo-fleet-api fleet.reservations.write",
            client: "rotamo-rides");

        succeeded.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_WhenTheTokenLacksTheScope_ShouldFail()
    {
        var succeeded = await HandleAsync(
            new ScopeRequirement(Scopes.FleetReservationsWrite, []),
            scope: "fleet.telemetry.read",
            client: "rotamo-rides");

        succeeded.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_WhenTheScopeIsOnlyAPrefixOfAnother_ShouldFail()
    {
        var succeeded = await HandleAsync(
            new ScopeRequirement("fleet.reservations", []),
            scope: "fleet.reservations.write",
            client: "rotamo-rides");

        succeeded.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_WhenTheClientIsNotAllowed_ShouldFail()
    {
        var succeeded = await HandleAsync(
            new ScopeRequirement(Scopes.FleetReservationsWrite, [ClientIds.Rides]),
            scope: "fleet.reservations.write",
            client: "rotamo-billing");

        succeeded.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_WhenTheClientIsAllowed_ShouldSucceed()
    {
        var succeeded = await HandleAsync(
            new ScopeRequirement(Scopes.FleetReservationsWrite, [ClientIds.Rides]),
            scope: "fleet.reservations.write",
            client: ClientIds.Rides);

        succeeded.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_WhenThereIsNoScopeClaim_ShouldFail()
    {
        var requirement = new ScopeRequirement(Scopes.FleetReservationsWrite, []);
        var user = new ClaimsPrincipal(new ClaimsIdentity(authenticationType: "test"));
        var context = new AuthorizationHandlerContext([requirement], user, resource: null);

        await new ScopeAuthorizationHandler().HandleAsync(context);

        context.HasSucceeded.ShouldBeFalse();
    }

    private static async Task<bool> HandleAsync(
        ScopeRequirement requirement,
        string scope,
        string client)
    {
        var identity = new ClaimsIdentity(
            [new Claim(SecurityClaimTypes.Scope, scope), new Claim(SecurityClaimTypes.AuthorizedParty, client)],
            "test");
        var context = new AuthorizationHandlerContext([requirement], new ClaimsPrincipal(identity), resource: null);

        await new ScopeAuthorizationHandler().HandleAsync(context);

        return context.HasSucceeded;
    }
}
