using Mediator;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Rides.Application.Dtos;
using Rotamo.Rides.Application.Mappings;
using Rotamo.Rides.Application.Services.Abstractions;
using Rotamo.Rides.Domain.Abstractions;
using Rotamo.Rides.Domain.Entities;

namespace Rotamo.Rides.Application.Commands.CancelRide;

/// <summary>Handles <see cref="CancelRideCommand"/>.</summary>
/// <param name="rideRepository">The ride repository.</param>
/// <param name="timeProvider">The clock.</param>
/// <param name="vehicleReleaseService">Releases the vehicle once the ride is cancelled.</param>
public sealed class CancelRideCommandHandler(
    IRideRepository rideRepository,
    TimeProvider timeProvider,
    IVehicleReleaseService vehicleReleaseService)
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
        await rideRepository.SaveChangesAsync(cancellationToken);

        // A failed release is logged and does not undo the cancellation. A confirmed reservation does not expire:
        // the vehicle stays in a ride in Fleet until it is released again.
        await vehicleReleaseService.TryReleaseAsync(ride.VehicleId, ride.Id);

        return ride.ToDto();
    }
}
