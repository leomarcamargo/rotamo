using System.Text.Json;
using Rotamo.Contracts.Events;
using Rotamo.Contracts.Events.Rides;
using Rotamo.Fleet.Application.Services.Abstractions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Consuming.Abstractions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Exceptions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;

namespace Rotamo.Fleet.Worker.Consumers;

/// <summary>
/// Handles the messages of <c>fleet.rides-events</c>: a requested ride gets its vehicle unlocked, and a ride that
/// finished, failed or was cancelled gets its vehicle locked and released. The inbox and the outbox are used by the
/// service, in the transaction of the change.
/// </summary>
/// <param name="rideVehicleService">Unlocks or releases the vehicle of each event.</param>
internal sealed class RidesEventsHandler(IRideVehicleService rideVehicleService) : IMessageHandler
{
    /// <inheritdoc />
    public async Task HandleAsync(
        IncomingMessage message,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        var envelope = message.Envelope;

        try
        {
            switch (envelope.Type)
            {
                case var type when type == RideRequested.Type:
                    var requested = EventJson.Deserialize<RideRequested>(message.Body.Span);
                    await rideVehicleService.UnlockAsync(
                        envelope.Id,
                        envelope.AggregateVersion,
                        requested.RideId,
                        requested.VehicleId,
                        cancellationToken);
                    break;

                case var type when type == RideFinished.Type:
                    var finished = EventJson.Deserialize<RideFinished>(message.Body.Span);
                    await ReleaseAsync(envelope, finished.RideId, finished.VehicleId, cancellationToken);
                    break;

                case var type when type == RideFailed.Type:
                    var failed = EventJson.Deserialize<RideFailed>(message.Body.Span);
                    await ReleaseAsync(envelope, failed.RideId, failed.VehicleId, cancellationToken);
                    break;

                case var type when type == RideCancelled.Type:
                    var cancelled = EventJson.Deserialize<RideCancelled>(message.Body.Span);
                    await ReleaseAsync(envelope, cancelled.RideId, cancelled.VehicleId, cancellationToken);
                    break;

                default:
                    throw new PermanentMessageException($"The queue does not handle the event type '{envelope.Type}'.");
            }
        }
        catch (JsonException exception)
        {
            // A body that does not match the contract never will, however many times it is retried.
            throw new PermanentMessageException("The body of the message is not a valid event.", exception);
        }
    }

    private async Task ReleaseAsync(
        EventEnvelope envelope,
        Guid rideId,
        Guid vehicleId,
        CancellationToken cancellationToken) =>
        await rideVehicleService.ReleaseAsync(
            envelope.Id,
            envelope.AggregateVersion,
            rideId,
            vehicleId,
            cancellationToken);
}
