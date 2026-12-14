using Rotamo.Backoffice.ApiClients.Models;
using Rotamo.Backoffice.Constants;

namespace Rotamo.Backoffice.Models;

/// <summary>What the home page shows: how the fleet and the accounts stand right now.</summary>
/// <param name="VehiclesByStatus">How many vehicles have each status. Every status is present, with zero when none has it.</param>
/// <param name="AccountsByStatus">How many accounts have each status. Every status is present.</param>
/// <param name="RecentAccounts">The most recent accounts, newest first.</param>
public sealed record DashboardSummary(
    IReadOnlyDictionary<string, int> VehiclesByStatus,
    IReadOnlyDictionary<string, int> AccountsByStatus,
    IReadOnlyList<AccountResponse> RecentAccounts)
{
    /// <summary>Gets how many vehicles the fleet has.</summary>
    public int VehicleTotal => VehiclesByStatus.Values.Sum();

    /// <summary>Gets how many vehicles are reserved or in a ride.</summary>
    public int VehiclesInUse => Vehicles(VehicleStatuses.Reserved) + Vehicles(VehicleStatuses.InRide);

    /// <summary>Gets the share of the fleet that is reserved or in a ride, from 0 to 100.</summary>
    public int InUsePercent => VehicleTotal == 0 ? 0 : (int)Math.Round(100.0 * VehiclesInUse / VehicleTotal);

    /// <summary>Gets how many accounts exist.</summary>
    public int AccountTotal => AccountsByStatus.Values.Sum();

    /// <summary>Gets how many vehicles have a status.</summary>
    /// <param name="status">The status.</param>
    /// <returns>The count, zero when none.</returns>
    public int Vehicles(string status) => VehiclesByStatus.GetValueOrDefault(status);

    /// <summary>Gets how many accounts have a status.</summary>
    /// <param name="status">The status.</param>
    /// <returns>The count, zero when none.</returns>
    public int Accounts(string status) => AccountsByStatus.GetValueOrDefault(status);
}
