using Mediator;
using Rotamo.Application.Core.Messaging.Abstractions;
using Rotamo.Contracts.Events.Rides;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Rides.Application.Clients.Fleet;
using Rotamo.Rides.Application.Dtos;
using Rotamo.Rides.Application.Mappings;
using Rotamo.Rides.Domain.Abstractions;
using Rotamo.Rides.Domain.Entities;

namespace Rotamo.Rides.Application.Commands.FinishRide;

/// <summary>Handles <see cref="FinishRideCommand"/>.</summary>
/// <param name="rideRepository">The ride repository.</param>
/// <param name="fleetClient">The Fleet service.</param>
/// <param name="outbox">Holds the <see cref="RideFinished"/> event until the ride is saved.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class FinishRideCommandHandler(
    IRideRepository rideRepository,
    IFleetClient fleetClient,
    IOutbox outbox,
    TimeProvider timeProvider)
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

        // Fleet locks and releases the vehicle when it consumes the event. The event is saved with the ride, so a
        // finished ride always reaches Fleet, even if the broker is down now.
        outbox.Enqueue(
            new RideFinished(
                ride.Id,
                ride.AccountId,
                ride.VehicleId,
                ride.StartedAt!.Value,
                ride.FinishedAt!.Value,
                telemetry.OdometerKm,
                telemetry.EnergyPercent),
            ride.Id.ToString(),
            ride.Version);
        await rideRepository.SaveChangesAsync(cancellationToken);

        return ride.ToDto();
    }
}
