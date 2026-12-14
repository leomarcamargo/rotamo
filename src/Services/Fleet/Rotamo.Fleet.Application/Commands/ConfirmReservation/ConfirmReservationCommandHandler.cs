using Mediator;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Fleet.Domain.Abstractions;
using Rotamo.Fleet.Domain.Entities;
using Rotamo.Fleet.Domain.Enums;

namespace Rotamo.Fleet.Application.Commands.ConfirmReservation;

/// <summary>Handles <see cref="ConfirmReservationCommand"/>.</summary>
/// <param name="vehicleRepository">The vehicle repository.</param>
/// <param name="reservationRepository">The reservation repository.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class ConfirmReservationCommandHandler(
    IVehicleRepository vehicleRepository,
    IReservationRepository reservationRepository,
    TimeProvider timeProvider)
    : IRequestHandler<ConfirmReservationCommand, Unit>
{
    private const int Attempts = 3;

    /// <inheritdoc />
    public async ValueTask<Unit> Handle(
        ConfirmReservationCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var vehicle = await vehicleRepository.FindForUpdateAsync(request.VehicleId, cancellationToken)
                ?? throw new EntityNotFoundException(nameof(Vehicle), request.VehicleId);

            var reservation = await reservationRepository.FindByRideIdAsync(request.RideId, cancellationToken);
            if (reservation is null || reservation.VehicleId != vehicle.Id)
                throw new EntityNotFoundException(nameof(Reservation), request.RideId);

            if (reservation.Status == ReservationStatus.Confirmed)
                return Unit.Value;

            reservation.Confirm();
            vehicle.ConfirmRide(request.RideId, timeProvider);

            if (await vehicleRepository.TrySaveChangesAsync(cancellationToken))
                return Unit.Value;
        }

        throw new BusinessException($"Vehicle '{request.VehicleId}' kept changing. Try again");
    }
}
