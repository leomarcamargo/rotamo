using Rotamo.Domain.Core.Exceptions;
using Rotamo.Rides.Domain.Entities;
using Rotamo.Rides.Domain.Enums;

namespace Rotamo.Rides.Domain.Abstractions;

/// <summary>Stores the rides.</summary>
public interface IRideRepository
{
    /// <summary>Lists one page of the rides of an account, the most recent first.</summary>
    /// <param name="accountId">The account identifier.</param>
    /// <param name="status">Only this status, when given.</param>
    /// <param name="skip">How many matches come before the page.</param>
    /// <param name="take">The size of the page.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The page and the number of matches.</returns>
    Task<(IReadOnlyList<Ride> Items, int TotalCount)> ListByAccountAsync(
        Guid accountId,
        RideStatus? status,
        int skip,
        int take,
        CancellationToken cancellationToken);

    /// <summary>Lists the rides of an account on a vehicle, the most recent first.</summary>
    /// <param name="vehicleId">The vehicle identifier.</param>
    /// <param name="accountId">The account identifier.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The rides.</returns>
    Task<IReadOnlyList<Ride>> GetByVehicleIdAsync(
        Guid vehicleId,
        Guid accountId,
        CancellationToken cancellationToken);

    /// <summary>Checks whether a vehicle has an active ride, pending or in progress.</summary>
    /// <param name="vehicleId">The vehicle identifier.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns><see langword="true"/> when a ride of the vehicle is in progress.</returns>
    Task<bool> HasActiveRideAsync(
        Guid vehicleId,
        CancellationToken cancellationToken);

    /// <summary>Checks whether an account has an active ride, pending or in progress.</summary>
    /// <param name="accountId">The account identifier.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns><see langword="true"/> when a ride of the account is active.</returns>
    Task<bool> HasActiveRideForAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken);

    /// <summary>Finds a ride of an account by identifier. A ride of another account is not found.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="accountId">The account who owns the ride.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The ride, or <see langword="null"/>.</returns>
    Task<Ride?> FindByIdAsync(
        Guid id,
        Guid accountId,
        CancellationToken cancellationToken);

    /// <summary>Finds a ride by identifier, whoever owns it, to change it. Used by the consumers of events.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The ride, or <see langword="null"/>.</returns>
    Task<Ride?> FindAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <summary>Lists the identifiers of the rides that are still pending since before a moment, the oldest first.</summary>
    /// <param name="requestedBefore">The moment: a ride requested at or before it is stale.</param>
    /// <param name="take">The most identifiers to return.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The identifiers.</returns>
    Task<IReadOnlyList<Guid>> ListPendingIdsAsync(
        DateTimeOffset requestedBefore,
        int take,
        CancellationToken cancellationToken);

    /// <summary>Reads a ride of an account that will not be changed. A ride of another account is not found.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="accountId">The account who owns the ride.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The ride, or <see langword="null"/>.</returns>
    Task<Ride?> GetByIdAsync(
        Guid id,
        Guid accountId,
        CancellationToken cancellationToken);

    /// <summary>Checks in the database whether a ride is stored, whatever the change tracker holds.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns><see langword="true"/> when the ride is stored.</returns>
    Task<bool> ExistsAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <summary>Adds a ride and saves it.</summary>
    /// <param name="ride">The ride.</param>
    /// <param name="cancellationToken">Cancels the save.</param>
    /// <returns>A task that completes when the ride is stored.</returns>
    /// <exception cref="BusinessException">
    /// The vehicle or the account already has an active ride. The tracked entities are cleared.
    /// </exception>
    Task AddAsync(
        Ride ride,
        CancellationToken cancellationToken);

    /// <summary>Saves the changes made to loaded rides.</summary>
    /// <param name="cancellationToken">Cancels the save.</param>
    /// <returns>A task that completes when the changes are stored.</returns>
    /// <exception cref="BusinessException">
    /// Another request changed a ride at the same time. The tracked entities are cleared: load them again.
    /// </exception>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
