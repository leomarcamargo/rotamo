using Rotamo.Application.Core.Messaging.Abstractions;
using Rotamo.Contracts.Events.Fleet;
using Rotamo.Contracts.Topologies;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Fleet.Application.Services.Abstractions;
using Rotamo.Fleet.Domain.Abstractions;
using Rotamo.Fleet.Domain.Entities;
using Rotamo.Fleet.Domain.Enums;

namespace Rotamo.Fleet.Application.Services;

/// <summary>
/// The <see cref="IRideVehicleService"/> over the vehicle and reservation repositories, the telematics, the inbox and the
/// outbox. The inbox record and the event are saved in the unit of work of the change.
/// </summary>
/// <param name="vehicleRepository">The vehicle repository.</param>
/// <param name="reservationRepository">The reservation repository.</param>
/// <param name="vehicleLocker">The telematics of the vehicle.</param>
/// <param name="inbox">Drops a message that was already handled.</param>
/// <param name="outbox">Holds the result event until the change is saved.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class RideVehicleService(
    IVehicleRepository vehicleRepository,
    IReservationRepository reservationRepository,
    IVehicleLocker vehicleLocker,
    IInbox inbox,
    IOutbox outbox,
    TimeProvider timeProvider)
    : IRideVehicleService
{
    private const int Attempts = 3;

    /// <inheritdoc />
    public async Task UnlockAsync(
        Guid messageId,
        long rideVersion,
        Guid rideId,
        Guid vehicleId,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var isNew = await inbox.TryRegisterAsync(QueueNames.FleetRidesEvents, messageId, cancellationToken);
            if (!isNew)
                return;

            var vehicle = await vehicleRepository.FindForUpdateAsync(vehicleId, cancellationToken)
                ?? throw new EntityNotFoundException(nameof(Vehicle), vehicleId);

            var reservation = await reservationRepository.FindByRideIdAsync(rideId, cancellationToken);
            var isOutdated = reservation is not null && !reservation.TryAccept(rideVersion);
            if (isOutdated)
                return;

            var failure = await TryUnlockAsync(vehicle, reservation, rideId, cancellationToken);
            if (failure is not null)
                EnqueueFailure(vehicle, rideId, failure);

            var saved = await vehicleRepository.TrySaveChangesAsync(cancellationToken);
            if (saved)
                return;
        }

        throw new BusinessException($"Vehicle '{vehicleId}' kept changing. Try again");
    }

    /// <inheritdoc />
    public async Task ReleaseAsync(
        Guid messageId,
        long rideVersion,
        Guid rideId,
        Guid vehicleId,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var isNew = await inbox.TryRegisterAsync(QueueNames.FleetRidesEvents, messageId, cancellationToken);
            if (!isNew)
                return;

            var vehicle = await vehicleRepository.FindForUpdateAsync(vehicleId, cancellationToken)
                ?? throw new EntityNotFoundException(nameof(Vehicle), vehicleId);

            var reservation = await reservationRepository.FindByRideIdAsync(rideId, cancellationToken);
            var isOutdated = reservation is not null && !reservation.TryAccept(rideVersion);
            if (isOutdated)
                return;

            var reservationHolds = reservation is { Status: ReservationStatus.Active or ReservationStatus.Confirmed } &&
                reservation.VehicleId == vehicle.Id;

            // A vehicle held before reservations existed has no row: the ride still releases it.
            var heldWithoutReservation = reservation is null && vehicle.RideId == rideId;

            // A vehicle that another event already released only records the version of the ride.
            if (reservationHolds || heldWithoutReservation)
                await LockAndReleaseAsync(vehicle, reservation, rideId, cancellationToken);

            var saved = await vehicleRepository.TrySaveChangesAsync(cancellationToken);
            if (saved)
                return;
        }

        throw new BusinessException($"Vehicle '{vehicleId}' kept changing. Try again");
    }

    // Returns why the vehicle could not be unlocked, or null when the ride holds it unlocked.
    private async Task<string?> TryUnlockAsync(
        Vehicle vehicle,
        Reservation? reservation,
        Guid rideId,
        CancellationToken cancellationToken)
    {
        var holdsTheVehicle = reservation is { Status: ReservationStatus.Active } && reservation.VehicleId == vehicle.Id;
        if (!holdsTheVehicle)
            return $"The vehicle is not reserved for ride '{rideId}'";

        var telematicsResult = await vehicleLocker.UnlockAsync(vehicle, cancellationToken);
        if (!telematicsResult.Succeeded)
            return telematicsResult.Reason ?? "The vehicle did not unlock";

        try
        {
            // The vehicle checks the hold and the deadline first, so a refusal changes nothing.
            vehicle.ConfirmRide(rideId, timeProvider);
            reservation!.Confirm();
        }
        catch (BusinessException exception)
        {
            return exception.Message;
        }

        outbox.Enqueue(
            new VehicleUnlocked(vehicle.Id, rideId, timeProvider.GetUtcNow()),
            vehicle.Id.ToString(),
            vehicle.Version);

        return null;
    }

    private void EnqueueFailure(
        Vehicle vehicle,
        Guid rideId,
        string reason) =>
        outbox.Enqueue(
            new VehicleUnlockFailed(vehicle.Id, rideId, reason, timeProvider.GetUtcNow()),
            vehicle.Id.ToString(),
            vehicle.Version);

    private async Task LockAndReleaseAsync(
        Vehicle vehicle,
        Reservation? reservation,
        Guid rideId,
        CancellationToken cancellationToken)
    {
        var telematicsResult = await vehicleLocker.LockAsync(vehicle, cancellationToken);
        if (!telematicsResult.Succeeded)
            throw new DependencyUnavailableException(telematicsResult.Reason ?? "The vehicle did not lock");

        reservation?.Release();
        vehicle.Release(rideId);
    }
}
