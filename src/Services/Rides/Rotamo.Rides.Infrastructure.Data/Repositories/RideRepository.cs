using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Rides.Domain.Abstractions;
using Rotamo.Rides.Domain.Entities;
using Rotamo.Rides.Domain.Enums;
using Rotamo.Rides.Infrastructure.Data.Configurations;
using Rotamo.Rides.Infrastructure.Data.Contexts;

namespace Rotamo.Rides.Infrastructure.Data.Repositories;

/// <summary>The SQL Server implementation of <see cref="IRideRepository"/>.</summary>
/// <param name="ridesDbContext">The database context.</param>
internal sealed class RideRepository(RidesDbContext ridesDbContext) : IRideRepository
{
    // SQL Server error numbers of a duplicate in a unique index and in a unique or primary key constraint.
    private const int DuplicateIndexKey = 2601;
    private const int DuplicateConstraintKey = 2627;

    /// <inheritdoc />
    public async Task<(IReadOnlyList<Ride> Items, int TotalCount)> ListByAccountAsync(
        Guid accountId,
        RideStatus? status,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var query = ridesDbContext.Rides
            .AsNoTracking()
            .Where(ride => ride.AccountId == accountId);

        if (status is not null)
            query = query.Where(ride => ride.Status == status);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(ride => ride.CreatedAt)
            .ThenByDescending(ride => ride.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Ride>> GetByVehicleIdAsync(
        Guid vehicleId,
        Guid accountId,
        CancellationToken cancellationToken) =>
        await ridesDbContext.Rides
            .AsNoTracking()
            .Where(ride => ride.VehicleId == vehicleId && ride.AccountId == accountId)
            .OrderByDescending(ride => ride.CreatedAt)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<bool> HasActiveRideAsync(
        Guid vehicleId,
        CancellationToken cancellationToken) =>
        ridesDbContext.Rides.AnyAsync(
            ride => ride.VehicleId == vehicleId &&
                (ride.Status == RideStatus.Pending || ride.Status == RideStatus.InProgress),
            cancellationToken);

    /// <inheritdoc />
    public async Task<Ride?> FindByIdAsync(
        Guid id,
        Guid accountId,
        CancellationToken cancellationToken) =>
        await ridesDbContext.Rides.FirstOrDefaultAsync(
            ride => ride.Id == id && ride.AccountId == accountId,
            cancellationToken);

    /// <inheritdoc />
    public Task<Ride?> FindAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        ridesDbContext.Rides.FirstOrDefaultAsync(ride => ride.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> ListPendingIdsAsync(
        DateTimeOffset requestedBefore,
        int take,
        CancellationToken cancellationToken) =>
        await ridesDbContext.Rides
            .AsNoTracking()
            .Where(ride => ride.Status == RideStatus.Pending && ride.CreatedAt <= requestedBefore)
            .OrderBy(ride => ride.CreatedAt)
            .Select(ride => ride.Id)
            .Take(take)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<Ride?> GetByIdAsync(
        Guid id,
        Guid accountId,
        CancellationToken cancellationToken) =>
        ridesDbContext.Rides.AsNoTracking().FirstOrDefaultAsync(
            ride => ride.Id == id && ride.AccountId == accountId,
            cancellationToken);

    /// <inheritdoc />
    public Task<bool> ExistsAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        ridesDbContext.Rides.AsNoTracking().AnyAsync(ride => ride.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task AddAsync(
        Ride ride,
        CancellationToken cancellationToken)
    {
        ridesDbContext.Rides.Add(ride);
        await SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await ridesDbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            ridesDbContext.ChangeTracker.Clear();
            throw new BusinessException("The ride was changed by another request. Try again");
        }
        catch (DbUpdateException exception)
        {
            var message = ActiveRideMessage(exception);
            if (message is null)
                throw;

            ridesDbContext.ChangeTracker.Clear();
            throw new BusinessException(message);
        }
    }

    /// <inheritdoc />
    public Task<bool> HasActiveRideForAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken) =>
        ridesDbContext.Rides.AnyAsync(
            ride => ride.AccountId == accountId &&
                (ride.Status == RideStatus.Pending || ride.Status == RideStatus.InProgress),
            cancellationToken);

    // Only the two active-ride indexes count; any other duplicate key is not this rule and propagates.
    private static string? ActiveRideMessage(DbUpdateException exception)
    {
        if (exception.InnerException is not SqlException { Number: DuplicateIndexKey or DuplicateConstraintKey } sqlException)
            return null;

        if (sqlException.Message.Contains(RideConfiguration.ActiveAccountIndexName, StringComparison.Ordinal))
            return "The account already has a ride in progress";

        if (sqlException.Message.Contains(RideConfiguration.ActiveVehicleIndexName, StringComparison.Ordinal))
            return "The vehicle already has a ride in progress";

        return null;
    }
}
