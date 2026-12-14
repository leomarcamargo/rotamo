using Mediator;
using Rotamo.Fleet.Domain.Abstractions;
using Rotamo.Fleet.Domain.Enums;

namespace Rotamo.Fleet.Application.Commands.ReleaseExpiredReservations;

/// <summary>Handles <see cref="ReleaseExpiredReservationsCommand"/>.</summary>
/// <param name="vehicleRepository">The vehicle repository.</param>
/// <param name="reservationRepository">The reservation repository.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class ReleaseExpiredReservationsCommandHandler(
    IVehicleRepository vehicleRepository,
    IReservationRepository reservationRepository,
    TimeProvider timeProvider)
    : IRequestHandler<ReleaseExpiredReservationsCommand, int>
{
    /// <inheritdoc />
    public async ValueTask<int> Handle(
        ReleaseExpiredReservationsCommand request,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var vehicleIds = await vehicleRepository.ListIdsWithExpiredReservationAsync(now, cancellationToken);
        var released = 0;

        // One save per vehicle: a conflict leaves only that one for the next run.
        foreach (var vehicleId in vehicleIds)
        {
            var vehicle = await vehicleRepository.FindForUpdateAsync(vehicleId, cancellationToken);
            if (vehicle is not { Status: VehicleStatus.Reserved, RideId: { } rideId } || vehicle.ReservedUntil > now)
                continue;

            var reservation = await reservationRepository.FindByRideIdAsync(rideId, cancellationToken);
            if (reservation?.Status == ReservationStatus.Active)
                reservation.Expire();

            vehicle.Release(rideId);

            if (await vehicleRepository.TrySaveChangesAsync(cancellationToken))
                released++;
        }

        return released;
    }
}
