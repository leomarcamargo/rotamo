using System.Diagnostics;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Rotamo.Contracts.Events;
using Rotamo.Contracts.Events.Rides;
using Rotamo.Contracts.Topologies;
using Rotamo.Infrastructure.Core.Correlations;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Options;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.Messaging.Publishing;

public sealed class OutgoingMessageFactoryTests
{
    private static readonly RideRequested _payload = new(
        Guid.CreateVersion7(),
        Guid.CreateVersion7(),
        Guid.CreateVersion7(),
        new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));

    [Fact]
    public void Create_ShouldFillTheEnvelopeAndRouteByTheEventType()
    {
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 12, 1, 10, 5, 0, TimeSpan.Zero));
        var correlationContext = new CorrelationContext();
        using var scope = correlationContext.BeginScope("correlation-1");
        var outgoingMessageFactory = CreateFactory(correlationContext, timeProvider, "rides");

        var message = outgoingMessageFactory.Create(_payload, "ride-1", 3);

        message.Exchange.ShouldBe(ExchangeNames.Rides);
        message.RoutingKey.ShouldBe("ride.requested.v1");
        message.Envelope.Type.ShouldBe("ride.requested.v1");
        message.Envelope.Source.ShouldBe("rides");
        message.Envelope.Subject.ShouldBe("ride-1");
        message.Envelope.CorrelationId.ShouldBe("correlation-1");
        message.Envelope.AggregateVersion.ShouldBe(3);
        message.Envelope.Time.ShouldBe(timeProvider.GetUtcNow());
        EventJson.Deserialize<RideRequested>(message.Body.Span).ShouldBe(_payload);
    }

    [Fact]
    public void Create_WhenThereIsACurrentActivity_ShouldCarryItsTraceContext()
    {
        using var activitySource = new ActivitySource("test.outgoingMessageFactory");
        using var listener = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
        };
        ActivitySource.AddActivityListener(listener);
        using var activity = activitySource.StartActivity("request");
        var outgoingMessageFactory = CreateFactory(new CorrelationContext(), new FakeTimeProvider(), "rides");

        var message = outgoingMessageFactory.Create(_payload, "ride-1", 1);

        message.Envelope.Traceparent.ShouldBe(activity!.Id);
    }

    [Fact]
    public void Create_WhenTheSourceIsNotSet_ShouldThrow()
    {
        var outgoingMessageFactory = CreateFactory(new CorrelationContext(), new FakeTimeProvider(), string.Empty);

        Should.Throw<InvalidOperationException>(() => outgoingMessageFactory.Create(_payload, "ride-1", 1));
    }

    private static OutgoingMessageFactory CreateFactory(
        ICorrelationContext correlationContext,
        TimeProvider timeProvider,
        string source) =>
        new(
            Microsoft.Extensions.Options.Options.Create(new MessagingOptions { Source = source }),
            correlationContext,
            timeProvider);
}
