using Rotamo.Fleet.Domain.Entities;
using Rotamo.Fleet.Domain.Enums;

namespace Rotamo.Fleet.Domain.Abstractions;

/// <summary>
/// Stores the vehicles. What <c>Add</c> receives and what <see cref="FindForUpdateAsync"/> returns is written by
/// <see cref="SaveChangesAsync"/> or <see cref="TrySaveChangesAsync"/>, together with what <see cref="IReservationRepository"/>
/// received or returned, in one transaction.
/// </summary>
public interface IVehicleRepository
{
    /// <summary>Lists one page of the vehicles that match the filters, ordered by plate.</summary>
    /// <param name="status">Only this status, when given.</param>
    /// <param name="category">Only this category, when given.</param>
    /// <param name="energyType">Only this energy type, when given.</param>
    /// <param name="skip">How many matches come before the page.</param>
    /// <param name="take">The size of the page.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The page and the number of matches.</returns>
    Task<(IReadOnlyList<Vehicle> Items, int TotalCount)> ListAsync(
        VehicleStatus? status,
        VehicleCategory? category,
        EnergyType? energyType,
        int skip,
        int take,
        CancellationToken cancellationToken);

    /// <summary>Reads a vehicle that will not be changed.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The vehicle, or <see langword="null"/>.</returns>
    Task<Vehicle?> FindByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <summary>Checks whether a vehicle exists.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns><see langword="true"/> when the vehicle exists.</returns>
    Task<bool> ExistsAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <summary>Reads a vehicle that may be changed.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The vehicle, or <see langword="null"/>.</returns>
    Task<Vehicle?> FindForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <summary>Lists the reserved vehicles whose reservation is past its deadline, the oldest first, up to a batch.</summary>
    /// <param name="now">The current time.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The vehicle identifiers.</returns>
    Task<IReadOnlyList<Guid>> ListIdsWithExpiredReservationAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken);

    /// <summary>Checks whether a plate is already registered.</summary>
    /// <param name="plate">The license plate.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns><see langword="true"/> when a vehicle has the plate.</returns>
    Task<bool> PlateExistsAsync(
        string plate,
        CancellationToken cancellationToken);

    /// <summary>Adds a vehicle to be saved.</summary>
    /// <param name="vehicle">The vehicle.</param>
    void Add(Vehicle vehicle);

    /// <summary>Saves the pending additions and changes, all or none, failing when another request got there first.</summary>
    /// <param name="cancellationToken">Cancels the save.</param>
    /// <returns>The save.</returns>
    /// <exception cref="Rotamo.Domain.Core.Exceptions.BusinessException">
    /// A vehicle changed since it was read, or a unique value is taken.
    /// </exception>
    Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>Saves like <see cref="SaveChangesAsync"/>, for a caller that reacts to a conflict.</summary>
    /// <param name="cancellationToken">Cancels the save.</param>
    /// <returns>
    /// <see langword="false"/> when another request got there first: a vehicle changed since it was read, or a unique
    /// value is taken. Nothing is then saved and what was read is forgotten, so it has to be read again.
    /// </returns>
    Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken);
}
