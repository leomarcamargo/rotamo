using Mediator;
using Rotamo.Application.Core.Messaging.Abstractions;
using Rotamo.Contracts.Events.Rides;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Rides.Application.Dtos;
using Rotamo.Rides.Application.Mappings;
using Rotamo.Rides.Domain.Abstractions;
using Rotamo.Rides.Domain.Entities;

namespace Rotamo.Rides.Application.Commands.CancelRide;

/// <summary>Handles <see cref="CancelRideCommand"/>.</summary>
/// <param name="rideRepository">The ride repository.</param>
/// <param name="outbox">Holds the <see cref="RideCancelled"/> event until the ride is saved.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class CancelRideCommandHandler(
    IRideRepository rideRepository,
    IOutbox outbox,
    TimeProvider timeProvider)
    : IRequestHandler<CancelRideCommand, RideDto>
{
    /// <inheritdoc />
    public async ValueTask<RideDto> Handle(
        CancelRideCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var ride = await rideRepository.FindByIdAsync(request.Id, request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Ride), request.Id);

        ride.Cancel(timeProvider);

        // Fleet releases the vehicle when it consumes the event, which is saved with the cancellation.
        outbox.Enqueue(
            new RideCancelled(ride.Id, ride.AccountId, ride.VehicleId, ride.FinishedAt!.Value),
            ride.Id.ToString(),
            ride.Version);
        await rideRepository.SaveChangesAsync(cancellationToken);

        return ride.ToDto();
    }
}
