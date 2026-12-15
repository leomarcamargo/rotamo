using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fakes;
using Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fixtures;
using Rotamo.Infrastructure.CrossCutting.Messaging.Records;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.ReliableMessaging.Outbox;

public sealed class OutboxPublisherTests(ReliableMessagingSqlFixture sqlFixture) : IClassFixture<ReliableMessagingSqlFixture>
{
    [Fact]
    public async Task PublishPendingAsync_ShouldPublishTheMessagesAndMarkThemAsPublished()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);
        var recordingEventPublisher = new RecordingEventPublisher();
        await using var outboxHarness = new OutboxHarness(connectionString, recordingEventPublisher, new FakeTimeProvider());
        var firstId = await outboxHarness.EnqueueAsync("ride-1", 1, cancellationToken);
        var secondId = await outboxHarness.EnqueueAsync("ride-2", 1, cancellationToken);

        var published = await outboxHarness.Publisher.PublishPendingAsync(cancellationToken);

        published.ShouldBe(2);
        recordingEventPublisher.Published.Select(message => message.Envelope.Id).ShouldBe([firstId, secondId], ignoreOrder: true);
        await using var readContext = outboxHarness.CreateContext();
        var stored = await readContext.Set<OutboxMessage>().ToListAsync(cancellationToken);
        stored.ShouldAllBe(outboxMessage => outboxMessage.PublishedAt != null);
    }

    [Fact]
    public async Task PublishPendingAsync_WhenCalledAgain_ShouldNotPublishTheSameMessageTwice()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);
        var recordingEventPublisher = new RecordingEventPublisher();
        await using var outboxHarness = new OutboxHarness(connectionString, recordingEventPublisher, new FakeTimeProvider());
        await outboxHarness.EnqueueAsync("ride-1", 1, cancellationToken);

        await outboxHarness.Publisher.PublishPendingAsync(cancellationToken);
        var secondCycle = await outboxHarness.Publisher.PublishPendingAsync(cancellationToken);

        secondCycle.ShouldBe(0);
        recordingEventPublisher.Published.Count.ShouldBe(1);
    }

    [Fact]
    public async Task PublishPendingAsync_WhenTheBrokerIsDown_ShouldKeepTheMessagePendingAndPublishItLater()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);
        var recordingEventPublisher = new RecordingEventPublisher { FailWhen = _ => true };
        await using var outboxHarness = new OutboxHarness(connectionString, recordingEventPublisher, new FakeTimeProvider());
        var messageId = await outboxHarness.EnqueueAsync("ride-1", 1, cancellationToken);

        var whileDown = await outboxHarness.Publisher.PublishPendingAsync(cancellationToken);

        whileDown.ShouldBe(0);
        await using (var readContext = outboxHarness.CreateContext())
        {
            var pending = await readContext.Set<OutboxMessage>().SingleAsync(cancellationToken);
            pending.PublishedAt.ShouldBeNull();
            pending.Attempts.ShouldBe(1);
            pending.LastError.ShouldBe("The broker is down.");
        }

        recordingEventPublisher.FailWhen = _ => false;
        var afterRecovery = await outboxHarness.Publisher.PublishPendingAsync(cancellationToken);

        afterRecovery.ShouldBe(1);
        recordingEventPublisher.Published.Single().Envelope.Id.ShouldBe(messageId);
    }

    [Fact]
    public async Task PublishPendingAsync_WhenOneMessageFails_ShouldStillPublishTheOthers()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);
        var recordingEventPublisher = new RecordingEventPublisher { FailWhen = message => message.Envelope.Subject == "ride-bad" };
        await using var outboxHarness = new OutboxHarness(connectionString, recordingEventPublisher, new FakeTimeProvider());
        await outboxHarness.EnqueueAsync("ride-1", 1, cancellationToken);
        await outboxHarness.EnqueueAsync("ride-bad", 1, cancellationToken);
        await outboxHarness.EnqueueAsync("ride-2", 1, cancellationToken);

        var published = await outboxHarness.Publisher.PublishPendingAsync(cancellationToken);

        published.ShouldBe(2);
        recordingEventPublisher.Published.Select(message => message.Envelope.Subject).ShouldBe(["ride-1", "ride-2"], ignoreOrder: true);
        await using var readContext = outboxHarness.CreateContext();
        var stillPending = await readContext.Set<OutboxMessage>().SingleAsync(outboxMessage => outboxMessage.PublishedAt == null, cancellationToken);
        stillPending.Subject.ShouldBe("ride-bad");
    }

    [Fact]
    public async Task PublishPendingAsync_WhenTwoPublishersRunTogether_ShouldPublishEachMessageOnce()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);
        var recordingEventPublisher = new RecordingEventPublisher { Delay = TimeSpan.FromMilliseconds(300) };
        await using var firstHarness = new OutboxHarness(connectionString, recordingEventPublisher, new FakeTimeProvider(), options => options.BatchSize = 5);
        await using var secondHarness = new OutboxHarness(connectionString, recordingEventPublisher, new FakeTimeProvider(), options => options.BatchSize = 5);

        for (var index = 0; index < 10; index++)
            await firstHarness.EnqueueAsync($"ride-{index}", 1, cancellationToken);

        var results = await Task.WhenAll(
            firstHarness.Publisher.PublishPendingAsync(cancellationToken),
            secondHarness.Publisher.PublishPendingAsync(cancellationToken));

        results.Sum().ShouldBe(10);
        recordingEventPublisher.Published.Select(message => message.Envelope.Id).Distinct().Count().ShouldBe(10);
    }

    [Fact]
    public async Task DeletePublishedAsync_ShouldDeleteOnlyTheMessagesPublishedBeforeTheRetention()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);
        var recordingEventPublisher = new RecordingEventPublisher { FailWhen = message => message.Envelope.Subject == "ride-pending" };
        var fakeTimeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));
        await using var outboxHarness = new OutboxHarness(connectionString, recordingEventPublisher, fakeTimeProvider);
        await outboxHarness.EnqueueAsync("ride-old", 1, cancellationToken);
        await outboxHarness.EnqueueAsync("ride-pending", 1, cancellationToken);
        await outboxHarness.Publisher.PublishPendingAsync(cancellationToken);
        fakeTimeProvider.Advance(TimeSpan.FromDays(8));

        await outboxHarness.Publisher.DeletePublishedAsync(cancellationToken);

        await using var readContext = outboxHarness.CreateContext();
        var remaining = await readContext.Set<OutboxMessage>().ToListAsync(cancellationToken);
        remaining.Select(outboxMessage => outboxMessage.Subject).ShouldBe(["ride-pending"]);
    }
}
