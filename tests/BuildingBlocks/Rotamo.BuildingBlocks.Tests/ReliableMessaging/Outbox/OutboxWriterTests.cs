using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fakes;
using Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fixtures;
using Rotamo.Infrastructure.CrossCutting.Messaging.Records;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.ReliableMessaging.Outbox;

public sealed class OutboxWriterTests(ReliableMessagingSqlFixture sqlFixture) : IClassFixture<ReliableMessagingSqlFixture>
{
    [Fact]
    public async Task Enqueue_ShouldSaveTheMessageInTheSameTransactionAsTheData()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);
        await using var outboxHarness = new OutboxHarness(connectionString, new RecordingEventPublisher(), new FakeTimeProvider());
        var effectId = Guid.CreateVersion7();

        await using (var reliableMessagingDbContext = outboxHarness.CreateContext())
        {
            reliableMessagingDbContext.Effects.Add(new Effect(effectId, Guid.CreateVersion7()));
            outboxHarness.CreateWriter(reliableMessagingDbContext).Enqueue(OutboxHarness.NewRideRequested(), "ride-1", 1);
            await reliableMessagingDbContext.SaveChangesAsync(cancellationToken);
        }

        await using var readContext = outboxHarness.CreateContext();
        (await readContext.Effects.CountAsync(cancellationToken)).ShouldBe(1);
        var outboxMessage = await readContext.Set<OutboxMessage>().SingleAsync(cancellationToken);
        outboxMessage.Type.ShouldBe("ride.requested.v1");
        outboxMessage.Subject.ShouldBe("ride-1");
        outboxMessage.AggregateVersion.ShouldBe(1);
        outboxMessage.PublishedAt.ShouldBeNull();
    }

    [Fact]
    public async Task Enqueue_WhenTheUnitOfWorkIsNotSaved_ShouldStoreNothing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);
        await using var outboxHarness = new OutboxHarness(connectionString, new RecordingEventPublisher(), new FakeTimeProvider());

        await using (var reliableMessagingDbContext = outboxHarness.CreateContext())
            outboxHarness.CreateWriter(reliableMessagingDbContext).Enqueue(OutboxHarness.NewRideRequested(), "ride-1", 1);

        await using var readContext = outboxHarness.CreateContext();
        (await readContext.Set<OutboxMessage>().CountAsync(cancellationToken)).ShouldBe(0);
    }
}
