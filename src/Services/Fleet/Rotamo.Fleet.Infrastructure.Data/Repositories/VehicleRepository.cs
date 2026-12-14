using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Fleet.Domain.Abstractions;
using Rotamo.Fleet.Domain.Entities;
using Rotamo.Fleet.Domain.Enums;
using Rotamo.Fleet.Infrastructure.Data.Contexts;

namespace Rotamo.Fleet.Infrastructure.Data.Repositories;

/// <summary>The SQL Server implementation of <see cref="IVehicleRepository"/>.</summary>
/// <param name="fleetDbContext">The database context.</param>
internal sealed class VehicleRepository(FleetDbContext fleetDbContext) : IVehicleRepository
{
    // SQL Server error numbers of a duplicate in a unique index and in a unique or primary key constraint.
    private const int DuplicateIndexKey = 2601;
    private const int DuplicateConstraintKey = 2627;

    // The most vehicles one expiry run releases; the next run takes the rest.
    private const int ExpiredBatchSize = 100;

    /// <inheritdoc />
    public async Task<(IReadOnlyList<Vehicle> Items, int TotalCount)> ListAsync(
        VehicleStatus? status,
        VehicleCategory? category,
        EnergyType? energyType,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var query = fleetDbContext.Vehicles.AsNoTracking();

        if (status is not null)
            query = query.Where(vehicle => vehicle.Status == status);

        if (category is not null)
            query = query.Where(vehicle => vehicle.Category == category);

        if (energyType is not null)
            query = query.Where(vehicle => vehicle.EnergyType == energyType);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(vehicle => vehicle.Plate)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    /// <inheritdoc />
    public Task<Vehicle?> FindByIdAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        fleetDbContext.Vehicles.AsNoTracking().FirstOrDefaultAsync(vehicle => vehicle.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<bool> ExistsAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        fleetDbContext.Vehicles.AnyAsync(vehicle => vehicle.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<Vehicle?> FindForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        fleetDbContext.Vehicles.FirstOrDefaultAsync(vehicle => vehicle.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> ListIdsWithExpiredReservationAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken) =>
        await fleetDbContext.Vehicles
            .Where(vehicle => vehicle.Status == VehicleStatus.Reserved && vehicle.ReservedUntil <= now)
            .OrderBy(vehicle => vehicle.ReservedUntil)
            .Select(vehicle => vehicle.Id)
            .Take(ExpiredBatchSize)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<bool> PlateExistsAsync(
        string plate,
        CancellationToken cancellationToken) =>
        fleetDbContext.Vehicles.AnyAsync(vehicle => vehicle.Plate == plate, cancellationToken);

    /// <inheritdoc />
    public void Add(Vehicle vehicle) => fleetDbContext.Vehicles.Add(vehicle);

    /// <inheritdoc />
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (!await TrySaveChangesAsync(cancellationToken))
            throw new BusinessException("The vehicle or its plate was changed by another request. Try again");
    }

    /// <inheritdoc />
    public async Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await fleetDbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (IsConflict(exception))
        {
            fleetDbContext.ChangeTracker.Clear();
            return false;
        }
    }

    private static bool IsConflict(DbUpdateException exception) =>
        exception is DbUpdateConcurrencyException ||
        exception.InnerException is SqlException { Number: DuplicateIndexKey or DuplicateConstraintKey };
}
