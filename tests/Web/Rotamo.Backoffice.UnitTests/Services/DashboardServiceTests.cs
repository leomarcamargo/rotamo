using Rotamo.Backoffice.ApiClients.Models;
using Rotamo.Backoffice.Constants;
using Rotamo.Backoffice.Services;
using Rotamo.Backoffice.UnitTests.Fakes;
using Shouldly;

namespace Rotamo.Backoffice.UnitTests.Services;

public sealed class DashboardServiceTests
{
    private readonly FakeFleetApiClient _fleetApiClient = new();
    private readonly FakeAccountsApiClient _accountsApiClient = new();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetSummary_ShouldCountTheVehiclesOfEachStatus()
    {
        _fleetApiClient.CountsByStatus[VehicleStatuses.Available] = 6;
        _fleetApiClient.CountsByStatus[VehicleStatuses.Reserved] = 1;
        _fleetApiClient.CountsByStatus[VehicleStatuses.InRide] = 2;
        _fleetApiClient.CountsByStatus[VehicleStatuses.Maintenance] = 1;

        var summary = await CreateService().GetSummaryAsync(Cancellation);

        summary.VehicleTotal.ShouldBe(10);
        summary.Vehicles(VehicleStatuses.Available).ShouldBe(6);
        summary.Vehicles(VehicleStatuses.Unavailable).ShouldBe(0);
        summary.VehiclesInUse.ShouldBe(3);
        summary.InUsePercent.ShouldBe(30);
    }

    [Fact]
    public async Task GetSummary_WhenTheFleetIsEmpty_ShouldNotDivideByZero()
    {
        var summary = await CreateService().GetSummaryAsync(Cancellation);

        summary.VehicleTotal.ShouldBe(0);
        summary.InUsePercent.ShouldBe(0);
    }

    [Fact]
    public async Task GetSummary_ShouldCountTheAccountsOfEachStatusAndListTheNewest()
    {
        _accountsApiClient.CountsByStatus[AccountStatuses.Active] = 4;
        _accountsApiClient.CountsByStatus[AccountStatuses.Blocked] = 1;
        _accountsApiClient.Recent.AddRange(
            Enumerable.Range(1, 7).Select(index =>
                new AccountResponse(Guid.CreateVersion7(), $"Account {index}", $"a{index}@x.test", null, AccountStatuses.Active, null, DateTimeOffset.UnixEpoch)));

        var summary = await CreateService().GetSummaryAsync(Cancellation);

        summary.AccountTotal.ShouldBe(5);
        summary.Accounts(AccountStatuses.Blocked).ShouldBe(1);
        summary.RecentAccounts.Count.ShouldBe(5);
    }

    private DashboardService CreateService() => new(_fleetApiClient, _accountsApiClient);
}
