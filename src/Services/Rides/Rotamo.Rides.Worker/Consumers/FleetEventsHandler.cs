using System.Text.Json;
using Rotamo.Contracts.Events;
using Rotamo.Contracts.Events.Fleet;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Consuming.Abstractions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Exceptions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;
using Rotamo.Rides.Application.Services.Abstractions;

namespace Rotamo.Rides.Worker.Consumers;

/// <summary>
/// Handles the messages of <c>rides.fleet-events</c>: the vehicle was unlocked, so the ride starts, or it could not be
/// unlocked, so the ride fails. The inbox and the outbox are used by the service, in the transaction of the change.
/// </summary>
/// <param name="pendingRideService">Starts or fails the pending ride of each event.</param>
internal sealed class FleetEventsHandler(IPendingRideService pendingRideService) : IMessageHandler
{
    /// <inheritdoc />
    public async Task HandleAsync(
        IncomingMessage message,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        var messageId = message.Envelope.Id;

        try
        {
            switch (message.Envelope.Type)
            {
                case var type when type == VehicleUnlocked.Type:
                    var unlocked = EventJson.Deserialize<VehicleUnlocked>(message.Body.Span);
                    await pendingRideService.StartAsync(messageId, unlocked.RideId, cancellationToken);
                    break;

                case var type when type == VehicleUnlockFailed.Type:
                    var failed = EventJson.Deserialize<VehicleUnlockFailed>(message.Body.Span);
                    await pendingRideService.FailAsync(messageId, failed.RideId, failed.Reason, cancellationToken);
                    break;

                // The queue is bound to every Fleet event, but the saga only needs these two. The others are for
                // other consumers, so they are acknowledged and dropped instead of parked as dead letters.
                case var type when type == VehicleStatusChanged.Type:
                    break;

                default:
                    throw new PermanentMessageException($"The queue does not handle the event type '{message.Envelope.Type}'.");
            }
        }
        catch (JsonException exception)
        {
            // A body that does not match the contract never will, however many times it is retried.
            throw new PermanentMessageException("The body of the message is not a valid event.", exception);
        }
    }
}
