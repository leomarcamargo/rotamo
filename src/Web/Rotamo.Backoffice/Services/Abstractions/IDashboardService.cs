using Rotamo.Backoffice.ApiClients.Exceptions;
using Rotamo.Backoffice.Models;

namespace Rotamo.Backoffice.Services.Abstractions;

/// <summary>Builds the figures of the home page from the APIs that already exist.</summary>
public interface IDashboardService
{
    /// <summary>Counts the vehicles and the accounts by status and takes the latest accounts.</summary>
    /// <param name="cancellationToken">Cancels the calls.</param>
    /// <returns>The summary.</returns>
    /// <exception cref="ApiException">An API refused a call.</exception>
    Task<DashboardSummary> GetSummaryAsync(CancellationToken cancellationToken);
}
