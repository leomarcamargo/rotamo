using System.Text;
using Rotamo.Contracts.Events;
using Rotamo.Infrastructure.CrossCutting.Messaging.Records;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.ReliableMessaging.Records;

public sealed class OutboxMessageTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ToOutgoingMessage_ShouldRebuildTheMessageThatWasStored()
    {
        var original = NewMessage();

        var rebuilt = OutboxMessage.Create(original, _now).ToOutgoingMessage();

        rebuilt.Exchange.ShouldBe(original.Exchange);
        rebuilt.RoutingKey.ShouldBe(original.RoutingKey);
        rebuilt.Envelope.ShouldBe(original.Envelope);
        Encoding.UTF8.GetString(rebuilt.Body.Span).ShouldBe(Encoding.UTF8.GetString(original.Body.Span));
    }

    [Fact]
    public void Create_ShouldStartPending()
    {
        var outboxMessage = OutboxMessage.Create(NewMessage(), _now);

        outboxMessage.PublishedAt.ShouldBeNull();
        outboxMessage.Attempts.ShouldBe(0);
        outboxMessage.CreatedAt.ShouldBe(_now);
    }

    [Fact]
    public void RegisterFailure_ShouldCountTheAttemptAndKeepTheMessagePending()
    {
        var outboxMessage = OutboxMessage.Create(NewMessage(), _now);

        outboxMessage.RegisterFailure("The broker is down.");
        outboxMessage.RegisterFailure("The broker is still down.");

        outboxMessage.Attempts.ShouldBe(2);
        outboxMessage.LastError.ShouldBe("The broker is still down.");
        outboxMessage.PublishedAt.ShouldBeNull();
    }

    [Fact]
    public void RegisterFailure_WhenTheErrorIsLong_ShouldTruncateIt()
    {
        var outboxMessage = OutboxMessage.Create(NewMessage(), _now);

        outboxMessage.RegisterFailure(new string('x', OutboxMessage.MaxErrorLength + 500));

        outboxMessage.LastError!.Length.ShouldBe(OutboxMessage.MaxErrorLength);
    }

    [Fact]
    public void MarkPublished_ShouldClearTheLastError()
    {
        var outboxMessage = OutboxMessage.Create(NewMessage(), _now);
        outboxMessage.RegisterFailure("The broker is down.");

        outboxMessage.MarkPublished(_now.AddSeconds(5));

        outboxMessage.PublishedAt.ShouldBe(_now.AddSeconds(5));
        outboxMessage.LastError.ShouldBeNull();
    }

    private static OutgoingMessage NewMessage()
    {
        var envelope = new EventEnvelope(
            Guid.CreateVersion7(),
            "ride.requested.v1",
            "tests",
            _now,
            "ride-1",
            "correlation-1",
            "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01",
            3);

        return new OutgoingMessage("rotamo.rides", "ride.requested.v1", envelope, Encoding.UTF8.GetBytes("{\"rideId\":\"1\"}"));
    }
}
