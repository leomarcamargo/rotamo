using Rotamo.BuildingBlocks.Tests.Messaging.Fakes;
using Rotamo.BuildingBlocks.Tests.Messaging.Fixtures;
using Rotamo.Contracts.Events;
using Rotamo.Contracts.Events.Rides;
using Rotamo.Contracts.Topologies;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Exceptions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.Messaging.Publishing;

public sealed class PublisherIntegrationTests(MessagingFixture messagingFixture) : IClassFixture<MessagingFixture>
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(20);

    [Fact]
    public async Task PublishAsync_WhenNoQueueIsBound_ShouldThrowUnroutableMessageException()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await messagingFixture.PurgeAsync(cancellationToken);
        await using var runningService = await messagingFixture.StartServiceAsync(
            QueueNames.FleetRidesEvents,
            new HandlerScript(),
            new RecordingDeadLetterWriter(),
            cancellationToken);
        var outgoingMessageFactory = runningService.OutgoingMessageFactory;
        var valid = outgoingMessageFactory.Create(NewRideRequested(), "ride-1", 1);
        var unroutable = valid with { RoutingKey = "ride.unknown.v1" };

        var exception = await Should.ThrowAsync<UnroutableMessageException>(
            () => runningService.EventPublisher.PublishAsync(unroutable, cancellationToken));

        exception.RoutingKey.ShouldBe("ride.unknown.v1");
        exception.Exchange.ShouldBe(ExchangeNames.Rides);
    }

    [Fact]
    public async Task PublishAsync_ShouldDeliverTheEnvelopeAndTheBody()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await messagingFixture.PurgeAsync(cancellationToken);
        var handlerScript = new HandlerScript();
        await using var runningService = await messagingFixture.StartServiceAsync(
            QueueNames.FleetRidesEvents,
            handlerScript,
            new RecordingDeadLetterWriter(),
            cancellationToken);
        var payload = NewRideRequested();
        var message = runningService.OutgoingMessageFactory.Create(payload, "ride-1", 7);

        await runningService.EventPublisher.PublishAsync(message, cancellationToken);

        await Poll.UntilAsync(() => handlerScript.Handled.Count == 1, _timeout);
        var received = handlerScript.Handled[0].Message;
        received.Envelope.Id.ShouldBe(message.Envelope.Id);
        received.Envelope.Type.ShouldBe("ride.requested.v1");
        received.Envelope.Subject.ShouldBe("ride-1");
        received.Envelope.AggregateVersion.ShouldBe(7);
        received.Attempt.ShouldBe(0);
        EventJson.Deserialize<RideRequested>(received.Body.Span).ShouldBe(payload);
    }

    private static RideRequested NewRideRequested() =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));
}
