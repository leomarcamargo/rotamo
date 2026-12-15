using Mediator;
using Rotamo.Application.Core.Messaging.Abstractions;
using Rotamo.Contracts.Events.Rides;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Rides.Application.Clients.Accounts;
using Rotamo.Rides.Application.Clients.Fleet;
using Rotamo.Rides.Application.Dtos;
using Rotamo.Rides.Application.Locking;
using Rotamo.Rides.Application.Mappings;
using Rotamo.Rides.Application.Services.Abstractions;
using Rotamo.Rides.Domain.Abstractions;
using Rotamo.Rides.Domain.Entities;

namespace Rotamo.Rides.Application.Commands.StartRide;

/// <summary>
/// Handles <see cref="StartRideCommand"/>. A blocked account is refused first, before any lock is taken. Locks on the
/// vehicle and on the account serialize concurrent starts, and the
/// operation stops if either lock is lost. The vehicle is reserved in Fleet before the ride is stored. The ride is
/// stored as pending with its <see cref="RideRequested"/> event in the outbox, in one transaction: Fleet unlocks the
/// vehicle later and the ride starts when it says so. If anything fails after the reservation, it is released.
/// </summary>
/// <param name="rideRepository">The ride repository.</param>
/// <param name="accountsClient">The Accounts service, which knows whether the account is blocked.</param>
/// <param name="fleetClient">The Fleet service.</param>
/// <param name="rideStartLock">The locks that serialize starts.</param>
/// <param name="outbox">Holds the <see cref="RideRequested"/> event until the ride is saved.</param>
/// <param name="timeProvider">The clock.</param>
/// <param name="vehicleReleaseService">Releases the vehicle when the start fails.</param>
public sealed class StartRideCommandHandler(
    IRideRepository rideRepository,
    IAccountsClient accountsClient,
    IFleetClient fleetClient,
    RideStartLock rideStartLock,
    IOutbox outbox,
    TimeProvider timeProvider,
    IVehicleReleaseService vehicleReleaseService)
    : IRequestHandler<StartRideCommand, RideDto>
{
    private static readonly TimeSpan _storedCheckTimeout = TimeSpan.FromSeconds(5);

    /// <inheritdoc />
    public async ValueTask<RideDto> Handle(
        StartRideCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        // The status is checked before the locks, so a blocked account never holds one. An Accounts that does not answer
        // refuses the start (503): the block must not be bypassed by an outage.
        var accountIsBlocked = await accountsClient.IsBlockedAsync(request.AccountId, cancellationToken);
        if (accountIsBlocked)
            throw new ForbiddenException($"Account '{request.AccountId}' is blocked and cannot start rides");

        // A contended lock is refused after a short wait, before Fleet or the database are touched.
        await using var rideStartLease = await rideStartLock
            .AcquireAsync(request.VehicleId, request.AccountId, cancellationToken);

        try
        {
            return await StartAsync(request, rideStartLease.Token, cancellationToken);
        }
        catch (OperationCanceledException) when (
            rideStartLease.IsLockLost &&
            !cancellationToken.IsCancellationRequested)
        {
            throw new BusinessException("The start was cancelled because its lock was lost. Try again");
        }
    }

    // The lease token stops the checks and the Fleet calls when a lock is lost. The write itself only observes the
    // request token: once it is sent, cancelling it could report a failure for a ride that was committed.
    private async ValueTask<RideDto> StartAsync(
        StartRideCommand request,
        CancellationToken leaseToken,
        CancellationToken cancellationToken)
    {
        var vehicleId = request.VehicleId;

        // A fast answer for the account, before the call to Fleet. The unique index is the final guarantee.
        var accountHasActiveRide = await rideRepository.HasActiveRideForAccountAsync(request.AccountId, leaseToken);
        if (accountHasActiveRide)
            throw new BusinessException($"Account '{request.AccountId}' already has a ride in progress");

        // A fast answer for the vehicle. The unique index of the database is the final guarantee.
        var vehicleHasActiveRide = await rideRepository.HasActiveRideAsync(vehicleId, leaseToken);
        if (vehicleHasActiveRide)
            throw new BusinessException($"Vehicle '{vehicleId}' already has a ride in progress");

        var ride = Ride.Request(vehicleId, request.AccountId);

        try
        {
            // The ride id is the idempotency key of the reservation. Fleet refuses a vehicle that is not available.
            await fleetClient.ReserveVehicleAsync(vehicleId, ride.Id, leaseToken);

            // The ride stays pending until Fleet unlocks the vehicle and says so through an event. The event is saved
            // with the ride, so a ride is never stored without it.
            outbox.Enqueue(
                new RideRequested(ride.Id, ride.AccountId, vehicleId, timeProvider.GetUtcNow()),
                ride.Id.ToString(),
                ride.Version);
            leaseToken.ThrowIfCancellationRequested();
            await rideRepository.AddAsync(ride, cancellationToken);
        }
        catch (Exception exception)
        {
            // A refusal is a definite failure. Any other failure of the write may have come after the commit, as a
            // cancellation or a timeout does, and a stored ride must keep its vehicle.
            var mayBeStored = exception is not (BusinessException or EntityNotFoundException);
            var wasStored = mayBeStored && await WasStoredAsync(ride.Id);
            if (wasStored)
                return ride.ToDto();

            // Compensation: a reservation may exist even when its call failed, and releasing one that does not
            // exist is harmless.
            await vehicleReleaseService.TryReleaseAsync(vehicleId, ride.Id);
            throw;
        }

        return ride.ToDto();
    }

    // Asks the database itself. If it cannot answer, the failure propagates and the vehicle is not released: a ride
    // that may be stored must not lose its vehicle, and the reservation is left to be reconciled.
    private async Task<bool> WasStoredAsync(Guid rideId)
    {
        using var timeout = new CancellationTokenSource(_storedCheckTimeout);
        return await rideRepository.ExistsAsync(rideId, timeout.Token);
    }
}
