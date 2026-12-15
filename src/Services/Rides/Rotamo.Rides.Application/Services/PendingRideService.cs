using Microsoft.Extensions.Options;
using Rotamo.Application.Core.Messaging.Abstractions;
using Rotamo.Contracts.Events.Rides;
using Rotamo.Contracts.Topologies;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Rides.Application.Options;
using Rotamo.Rides.Application.Services.Abstractions;
using Rotamo.Rides.Domain.Abstractions;
using Rotamo.Rides.Domain.Entities;
using Rotamo.Rides.Domain.Enums;

namespace Rotamo.Rides.Application.Services;

/// <summary>
/// The <see cref="IPendingRideService"/> over the ride repository, the inbox and the outbox. The inbox record is saved in
/// the unit of work of the change, so a repeated message has no second effect.
/// </summary>
/// <param name="rideRepository">The ride repository.</param>
/// <param name="inbox">Drops a message that was already handled.</param>
/// <param name="outbox">Holds the events until the ride is saved.</param>
/// <param name="pendingRideOptions">How long a ride may stay pending.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class PendingRideService(
    IRideRepository rideRepository,
    IInbox inbox,
    IOutbox outbox,
    IOptions<PendingRideOptions> pendingRideOptions,
    TimeProvider timeProvider)
    : IPendingRideService
{
    private const string StaleReason = "The vehicle was not unlocked in time";

    // The most rides one run fails; the next run takes the rest.
    private const int StaleBatchSize = 100;

    /// <inheritdoc />
    public async Task StartAsync(
        Guid messageId,
        Guid rideId,
        CancellationToken cancellationToken)
    {
        var isNew = await inbox.TryRegisterAsync(QueueNames.RidesFleetEvents, messageId, cancellationToken);
        if (!isNew)
            return;

        var ride = await rideRepository.FindAsync(rideId, cancellationToken);
        if (ride is { Status: RideStatus.Pending })
        {
            ride.Start(timeProvider);
            outbox.Enqueue(
                new RideStarted(ride.Id, ride.AccountId, ride.VehicleId, ride.StartedAt!.Value),
                ride.Id.ToString(),
                ride.Version);
        }

        // The inbox record is saved even when the ride ignores the message.
        await rideRepository.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task FailAsync(
        Guid messageId,
        Guid rideId,
        string reason,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        var isNew = await inbox.TryRegisterAsync(QueueNames.RidesFleetEvents, messageId, cancellationToken);
        if (!isNew)
            return;

        var ride = await rideRepository.FindAsync(rideId, cancellationToken);
        if (ride is { Status: RideStatus.Pending })
            Fail(ride, reason);

        // The inbox record is saved even when the ride ignores the message.
        await rideRepository.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<int> FailStaleAsync(CancellationToken cancellationToken)
    {
        var requestedBefore = timeProvider.GetUtcNow() - pendingRideOptions.Value.Timeout;
        var rideIds = await rideRepository.ListPendingIdsAsync(requestedBefore, StaleBatchSize, cancellationToken);
        var failed = 0;

        foreach (var rideId in rideIds)
        {
            var ride = await rideRepository.FindAsync(rideId, cancellationToken);
            if (ride is not { Status: RideStatus.Pending })
                continue;

            Fail(ride, StaleReason);

            try
            {
                await rideRepository.SaveChangesAsync(cancellationToken);
                failed++;
            }
            catch (BusinessException)
            {
                // The ride changed at the same time, for instance because the vehicle was unlocked after all.
            }
        }

        return failed;
    }

    private void Fail(
        Ride ride,
        string reason)
    {
        ride.Fail(reason, timeProvider);
        outbox.Enqueue(
            new RideFailed(ride.Id, ride.AccountId, ride.VehicleId, reason, ride.FinishedAt!.Value),
            ride.Id.ToString(),
            ride.Version);
    }
}
