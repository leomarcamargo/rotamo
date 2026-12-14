using System.Security.Claims;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Services;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.Security;

public sealed class RealmRoleClaimsMapperTests
{
    [Fact]
    public void Map_ShouldAddOneRoleClaimPerRealmRole()
    {
        var principal = PrincipalWith("""{"roles":["account","admin"]}""");

        RealmRoleClaimsMapper.Map(principal);

        principal.FindAll(SecurityClaimTypes.Role).Select(claim => claim.Value).ShouldBe(["account", "admin"]);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"other":[]}""")]
    [InlineData("""{"roles":"account"}""")]
    public void Map_WhenTheClaimHasNoRoleList_ShouldAddNothing(string realmAccess)
    {
        var principal = PrincipalWith(realmAccess);

        RealmRoleClaimsMapper.Map(principal);

        principal.FindAll(SecurityClaimTypes.Role).ShouldBeEmpty();
    }

    [Fact]
    public void Map_WhenThereIsNoRealmAccessClaim_ShouldAddNothing()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(authenticationType: "test"));

        RealmRoleClaimsMapper.Map(principal);

        principal.FindAll(SecurityClaimTypes.Role).ShouldBeEmpty();
    }

    private static ClaimsPrincipal PrincipalWith(string realmAccess) =>
        new(new ClaimsIdentity([new Claim(SecurityClaimTypes.RealmAccess, realmAccess)], "test"));
}
