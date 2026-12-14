using Rotamo.Backoffice.ApiClients.Abstractions;
using Rotamo.Backoffice.Constants;
using Rotamo.Backoffice.Models;
using Rotamo.Backoffice.Services.Abstractions;

namespace Rotamo.Backoffice.Services;

/// <summary>
/// The <see cref="IDashboardService"/>. The APIs have no route for totals, so each count is the <c>totalCount</c> of a
/// page of one item filtered by status. The calls run together.
/// </summary>
/// <param name="fleetApiClient">The client of the Fleet API.</param>
/// <param name="accountsApiClient">The client of the Accounts API.</param>
public sealed class DashboardService(
    IFleetApiClient fleetApiClient,
    IAccountsApiClient accountsApiClient) : IDashboardService
{
    private const int RecentAccountCount = 5;

    /// <inheritdoc />
    public async Task<DashboardSummary> GetSummaryAsync(CancellationToken cancellationToken)
    {
        var vehicleCounts = VehicleStatuses.All.ToDictionary(status => status, status => CountVehiclesAsync(status, cancellationToken));
        var accountCounts = AccountStatuses.All.ToDictionary(status => status, status => CountAccountsAsync(status, cancellationToken));
        var recent = accountsApiClient.ListAccountsAsync(null, 1, RecentAccountCount, cancellationToken);

        await Task.WhenAll([.. vehicleCounts.Values, .. accountCounts.Values, recent]);

        return new DashboardSummary(
            vehicleCounts.ToDictionary(count => count.Key, count => count.Value.Result),
            accountCounts.ToDictionary(count => count.Key, count => count.Value.Result),
            recent.Result.Items);
    }

    private async Task<int> CountVehiclesAsync(
        string status,
        CancellationToken cancellationToken)
    {
        var page = await fleetApiClient.ListVehiclesAsync(status, 1, 1, cancellationToken);
        return page.TotalCount;
    }

    private async Task<int> CountAccountsAsync(
        string status,
        CancellationToken cancellationToken)
    {
        var page = await accountsApiClient.ListAccountsAsync(status, 1, 1, cancellationToken);
        return page.TotalCount;
    }
}
