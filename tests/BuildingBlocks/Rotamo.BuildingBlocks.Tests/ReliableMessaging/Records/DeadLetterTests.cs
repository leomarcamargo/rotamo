using System.Text;
using Rotamo.Contracts.Events;
using Rotamo.Infrastructure.CrossCutting.Messaging.Records;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.ReliableMessaging.Records;

public sealed class DeadLetterTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ShouldKeepTheEnvelopeTheBodyAndTheError()
    {
        var envelope = new EventEnvelope(Guid.CreateVersion7(), "ride.requested.v1", "tests", _now, "ride-1", "correlation-1", null, 4);
        var body = Encoding.UTF8.GetBytes("{\"rideId\":\"1\"}");
        var message = new DeadLetterMessage("fleet.rides-events", envelope, body, "The vehicle does not exist.", 3);

        var deadLetter = DeadLetter.Create(message, Guid.CreateVersion7(), _now);

        deadLetter.Queue.ShouldBe("fleet.rides-events");
        deadLetter.MessageId.ShouldBe(envelope.Id);
        deadLetter.Type.ShouldBe("ride.requested.v1");
        deadLetter.Subject.ShouldBe("ride-1");
        deadLetter.AggregateVersion.ShouldBe(4);
        deadLetter.Body.ShouldBe(body);
        deadLetter.Error.ShouldBe("The vehicle does not exist.");
        deadLetter.Attempt.ShouldBe(3);
        deadLetter.CreatedAt.ShouldBe(_now);
    }

    [Fact]
    public void Create_WhenTheEnvelopeCouldNotBeRead_ShouldLeaveItsFieldsEmpty()
    {
        var body = Encoding.UTF8.GetBytes("not json");
        var message = new DeadLetterMessage("fleet.rides-events", null, body, "The headers are missing.", 0);

        var deadLetter = DeadLetter.Create(message, Guid.CreateVersion7(), _now);

        deadLetter.MessageId.ShouldBeNull();
        deadLetter.Type.ShouldBeNull();
        deadLetter.AggregateVersion.ShouldBeNull();
        deadLetter.Body.ShouldBe(body);
    }

    [Fact]
    public void Create_WhenTheErrorIsLong_ShouldTruncateIt()
    {
        var message = new DeadLetterMessage("fleet.rides-events", null, Array.Empty<byte>(), new string('x', DeadLetter.MaxErrorLength + 10), 0);

        var deadLetter = DeadLetter.Create(message, Guid.CreateVersion7(), _now);

        deadLetter.Error.Length.ShouldBe(DeadLetter.MaxErrorLength);
    }
}
