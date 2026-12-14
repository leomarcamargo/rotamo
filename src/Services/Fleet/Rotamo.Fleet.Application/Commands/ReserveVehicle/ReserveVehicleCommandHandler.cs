using Mediator;
using Microsoft.Extensions.Options;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Fleet.Application.Dtos;
using Rotamo.Fleet.Application.Mappings;
using Rotamo.Fleet.Application.Options;
using Rotamo.Fleet.Domain.Abstractions;
using Rotamo.Fleet.Domain.Entities;
using Rotamo.Fleet.Domain.Enums;

namespace Rotamo.Fleet.Application.Commands.ReserveVehicle;

/// <summary>Handles <see cref="ReserveVehicleCommand"/>.</summary>
/// <param name="vehicleRepository">The vehicle repository.</param>
/// <param name="reservationRepository">The reservation repository.</param>
/// <param name="reservationOptions">How long reservations last.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class ReserveVehicleCommandHandler(
    IVehicleRepository vehicleRepository,
    IReservationRepository reservationRepository,
    IOptions<ReservationOptions> reservationOptions,
    TimeProvider timeProvider)
    : IRequestHandler<ReserveVehicleCommand, ReservationDto>
{
    /// <inheritdoc />
    public async ValueTask<ReservationDto> Handle(
        ReserveVehicleCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        // The vehicle is read before the reservation. A repetition that commits between the two reads is then found
        // below, and one that commits after them makes the save fail on the version of the vehicle.
        var vehicle = await vehicleRepository.FindForUpdateAsync(request.VehicleId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Vehicle), request.VehicleId);

        var existing = await reservationRepository.FindByRideIdAsync(request.RideId, cancellationToken);
        if (existing is not null)
            return Repeat(existing, request);

        var now = timeProvider.GetUtcNow();
        await ReleaseLapsedReservationAsync(vehicle, now, cancellationToken);

        var until = now.Add(reservationOptions.Value.Duration);
        var reservation = vehicle.Reserve(request.RideId, until, timeProvider);
        reservationRepository.Add(reservation);

        if (await vehicleRepository.TrySaveChangesAsync(cancellationToken))
            return reservation.ToDto();

        var winner = await reservationRepository.FindByRideIdAsync(request.RideId, cancellationToken)
            ?? throw new BusinessException($"Vehicle '{request.VehicleId}' was taken by another request");

        return Repeat(winner, request);
    }

    // A reservation past its deadline no longer holds the vehicle, even before the job releases it.
    private async Task ReleaseLapsedReservationAsync(
        Vehicle vehicle,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (vehicle is not { Status: VehicleStatus.Reserved, RideId: { } lapsedRideId } || vehicle.ReservedUntil > now)
            return;

        var lapsed = await reservationRepository.FindByRideIdAsync(lapsedRideId, cancellationToken);
        if (lapsed?.Status == ReservationStatus.Active)
            lapsed.Expire();

        vehicle.Release(lapsedRideId);
    }

    private ReservationDto Repeat(
        Reservation reservation,
        ReserveVehicleCommand request)
    {
        if (reservation.VehicleId != request.VehicleId)
            throw new BusinessException($"Ride '{request.RideId}' already used its key on another vehicle");

        if (!reservation.Holds(timeProvider))
            throw new BusinessException($"The reservation of ride '{request.RideId}' no longer holds the vehicle");

        return reservation.ToDto();
    }
}
