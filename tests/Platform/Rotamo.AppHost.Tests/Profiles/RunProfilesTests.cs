using Rotamo.AppHost.Enums;
using Rotamo.AppHost.Profiles;
using Shouldly;

namespace Rotamo.AppHost.Tests.Profiles;

public sealed class RunProfilesTests
{
    [Fact]
    public void FromArguments_WhenNoProfileIsGiven_ShouldStartEverything()
    {
        var profile = RunProfiles.FromArguments([]);

        profile.Name.ShouldBe(RunProfiles.All);
        profile.Services.ShouldBe(["files", "accounts", "fleet", "rides", "gateway"]);
        profile.Resources.ShouldBe(Enum.GetValues<AppHostResource>(), ignoreOrder: true);
    }

    [Fact]
    public void Resolve_WhenTheProfileIsFleet_ShouldStartOnlyFleetWithItsStorage()
    {
        var profile = RunProfiles.Resolve("fleet");

        profile.Services.ShouldBe(["fleet"]);
        profile.Resources.ShouldBe(
            [AppHostResource.Redis, AppHostResource.Storage, AppHostResource.Keycloak, AppHostResource.OpenBao],
            ignoreOrder: true);
    }

    [Fact]
    public void Resolve_WhenTheProfileIsAccounts_ShouldStartFilesBeforeAccountsWithTheStorageOfFiles()
    {
        var profile = RunProfiles.Resolve("accounts");

        profile.Services.ShouldBe(["files", "accounts"]);
        profile.Resources.ShouldBe(
            [AppHostResource.Storage, AppHostResource.Keycloak, AppHostResource.OpenBao],
            ignoreOrder: true);
    }

    [Fact]
    public void Resolve_WhenTheProfileIsFiles_ShouldStartOnlyFilesWithItsStorage()
    {
        var profile = RunProfiles.Resolve("files");

        profile.Services.ShouldBe(["files"]);
        profile.Resources.ShouldBe(
            [AppHostResource.Storage, AppHostResource.Keycloak, AppHostResource.OpenBao],
            ignoreOrder: true);
    }

    [Fact]
    public void Resolve_WhenTheProfileIsRides_ShouldBringFleetAndAccountsWithFilesFirst()
    {
        var profile = RunProfiles.Resolve("rides");

        profile.Services.ShouldBe(["fleet", "files", "accounts", "rides"]);
        profile.Resources.ShouldBe(
            [AppHostResource.Redis, AppHostResource.Storage, AppHostResource.Keycloak, AppHostResource.OpenBao],
            ignoreOrder: true);
    }

    [Fact]
    public void Resolve_WhenTheProfileIsGateway_ShouldStartTheServicesItPublishesBeforeIt()
    {
        var profile = RunProfiles.Resolve("gateway");

        profile.Services.ShouldBe(["files", "accounts", "fleet", "rides", "gateway"]);
        profile.Resources.ShouldBe(
            [AppHostResource.Redis, AppHostResource.Storage, AppHostResource.Keycloak, AppHostResource.OpenBao],
            ignoreOrder: true);
    }

    [Theory]
    [InlineData("--profile", "rides")]
    [InlineData("--profile", "Rides")]
    [InlineData("--profile=rides")]
    public void FromArguments_WhenTheProfileIsOnTheCommandLine_ShouldReadIt(params string[] args) =>
        RunProfiles.FromArguments(args).Name.ShouldBe("rides");

    [Theory]
    [InlineData("--profile", "billing")]
    [InlineData("--profile=")]
    [InlineData("--profile")]
    public void FromArguments_WhenTheProfileIsUnknownOrMissing_ShouldThrowListingTheValidOnes(params string[] args) =>
        Should.Throw<ArgumentException>(() => RunProfiles.FromArguments(args)).Message.ShouldContain("rides");
}
