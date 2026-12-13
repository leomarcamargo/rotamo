using Mediator;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Rides.Application.Clients.Fleet;
using Rotamo.Rides.Application.Dtos;
using Rotamo.Rides.Application.Mappings;
using Rotamo.Rides.Application.Services.Abstractions;
using Rotamo.Rides.Domain.Abstractions;
using Rotamo.Rides.Domain.Entities;

namespace Rotamo.Rides.Application.Commands.FinishRide;

/// <summary>Handles <see cref="FinishRideCommand"/>.</summary>
/// <param name="rideRepository">The ride repository.</param>
/// <param name="fleetClient">The Fleet service.</param>
/// <param name="timeProvider">The clock.</param>
/// <param name="vehicleReleaseService">Releases the vehicle once the ride is over.</param>
public sealed class FinishRideCommandHandler(
    IRideRepository rideRepository,
    IFleetClient fleetClient,
    TimeProvider timeProvider,
    IVehicleReleaseService vehicleReleaseService)
    : IRequestHandler<FinishRideCommand, RideDto>
{
    /// <inheritdoc />
    public async ValueTask<RideDto> Handle(
        FinishRideCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var ride = await rideRepository.FindByIdAsync(request.Id, request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Ride), request.Id);

        // Refuse an ended ride before calling Fleet: Fleet being down must not hide the 409.
        ride.EnsureCanFinish();

        var telemetry = await fleetClient.GetLatestTelemetryAsync(ride.VehicleId, cancellationToken);

        ride.Finish(telemetry.OdometerKm, telemetry.EnergyPercent, timeProvider);
        await rideRepository.SaveChangesAsync(cancellationToken);

        // The ride is already over, so a failed release is logged and does not undo the finish. A confirmed
        // reservation does not expire: the vehicle stays in a ride in Fleet until it is released again.
        await vehicleReleaseService.TryReleaseAsync(ride.VehicleId, ride.Id);

        return ride.ToDto();
    }
}
