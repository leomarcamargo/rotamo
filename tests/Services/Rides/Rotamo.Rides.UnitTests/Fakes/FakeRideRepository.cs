using Rotamo.Rides.Domain.Abstractions;
using Rotamo.Rides.Domain.Entities;
using Rotamo.Rides.Domain.Enums;

namespace Rotamo.Rides.UnitTests.Fakes;

/// <summary>A ride repository whose write and whose check for a stored ride can be made to fail.</summary>
public sealed class FakeRideRepository : IRideRepository
{
    /// <summary>Gets or sets the exception thrown by the write, when set.</summary>
    public Exception? AddFailure { get; set; }

    /// <summary>Gets or sets whether the ride is stored in the database, whatever the write reported.</summary>
    public bool StoredDespiteFailure { get; set; }

    /// <summary>Gets or sets the exception thrown by the check for a stored ride, when set.</summary>
    public Exception? ExistsFailure { get; set; }

    /// <summary>Gets the rides stored, in order.</summary>
    public List<Ride> Stored { get; } = [];

    public Task AddAsync(
        Ride ride,
        CancellationToken cancellationToken)
    {
        if (AddFailure is not null)
            return Task.FromException(AddFailure);

        Stored.Add(ride);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        ExistsFailure is not null
            ? Task.FromException<bool>(ExistsFailure)
            : Task.FromResult(StoredDespiteFailure || Stored.Exists(ride => ride.Id == id));

    public Task<bool> HasActiveRideAsync(
        Guid vehicleId,
        CancellationToken cancellationToken) =>
        Task.FromResult(false);

    public Task<bool> HasActiveRideForAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken) =>
        Task.FromResult(false);

    public Task<Ride?> FindByIdAsync(
        Guid id,
        Guid accountId,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<Ride?> FindAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        Task.FromResult(Stored.Find(ride => ride.Id == id));

    public Task<IReadOnlyList<Guid>> ListPendingIdsAsync(
        DateTimeOffset requestedBefore,
        int take,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<Ride?> GetByIdAsync(
        Guid id,
        Guid accountId,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<Ride>> GetByVehicleIdAsync(
        Guid vehicleId,
        Guid accountId,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<(IReadOnlyList<Ride> Items, int TotalCount)> ListByAccountAsync(
        Guid accountId,
        RideStatus? status,
        int skip,
        int take,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
