using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fakes;
using Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fixtures;
using Rotamo.Contracts.Events;
using Rotamo.Infrastructure.CrossCutting.Messaging.DeadLetters;
using Rotamo.Infrastructure.CrossCutting.Messaging.Records;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.ReliableMessaging.DeadLetters;

public sealed class DeadLetterWriterTests(ReliableMessagingSqlFixture sqlFixture) : IClassFixture<ReliableMessagingSqlFixture>
{
    [Fact]
    public async Task WriteAsync_ShouldStoreTheMessageWithItsEnvelopeBodyAndError()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);
        var fakeTimeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));
        var envelope = new EventEnvelope(Guid.CreateVersion7(), "ride.requested.v1", "tests", fakeTimeProvider.GetUtcNow(), "ride-1", "correlation-1", null, 2);
        var body = Encoding.UTF8.GetBytes("{\"rideId\":\"1\"}");

        await using (var reliableMessagingDbContext = ReliableMessagingDbContext.Create(connectionString))
        {
            var deadLetterWriter = new DeadLetterWriter(reliableMessagingDbContext, fakeTimeProvider);
            await deadLetterWriter.WriteAsync(new DeadLetterMessage("fleet.rides-events", envelope, body, "The vehicle does not exist.", 3), cancellationToken);
        }

        await using var readContext = ReliableMessagingDbContext.Create(connectionString);
        var deadLetter = await readContext.Set<DeadLetter>().SingleAsync(cancellationToken);
        deadLetter.Queue.ShouldBe("fleet.rides-events");
        deadLetter.MessageId.ShouldBe(envelope.Id);
        deadLetter.Body.ShouldBe(body);
        deadLetter.Error.ShouldBe("The vehicle does not exist.");
        deadLetter.Attempt.ShouldBe(3);
        deadLetter.CreatedAt.ShouldBe(fakeTimeProvider.GetUtcNow());
    }

    [Fact]
    public async Task WriteAsync_WhenTheHeadersWereNotReadable_ShouldStillStoreTheBody()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);
        byte[] body = [0xFF, 0xFE, 0x00, 0x01];

        await using (var reliableMessagingDbContext = ReliableMessagingDbContext.Create(connectionString))
        {
            var deadLetterWriter = new DeadLetterWriter(reliableMessagingDbContext, new FakeTimeProvider());
            await deadLetterWriter.WriteAsync(new DeadLetterMessage("fleet.rides-events", null, body, "The headers are missing.", 0), cancellationToken);
        }

        await using var readContext = ReliableMessagingDbContext.Create(connectionString);
        var deadLetter = await readContext.Set<DeadLetter>().SingleAsync(cancellationToken);
        deadLetter.MessageId.ShouldBeNull();
        deadLetter.Body.ShouldBe(body);
    }

    [Fact]
    public async Task WriteAsync_WhenTheDatabaseIsDown_ShouldThrowSoTheConsumerDoesNotAcknowledge()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        const string Unreachable = "Server=127.0.0.1,1;Database=none;User Id=sa;Password=none;Encrypt=False;Connect Timeout=2";
        await using var reliableMessagingDbContext = ReliableMessagingDbContext.Create(Unreachable);
        var deadLetterWriter = new DeadLetterWriter(reliableMessagingDbContext, new FakeTimeProvider());
        var message = new DeadLetterMessage("fleet.rides-events", null, Encoding.UTF8.GetBytes("{}"), "Failed.", 0);

        await Should.ThrowAsync<Exception>(() => deadLetterWriter.WriteAsync(message, cancellationToken));
    }
}
