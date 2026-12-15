using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fakes;
using Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fixtures;
using Rotamo.Infrastructure.CrossCutting.Messaging.Inbox;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.ReliableMessaging.Inbox;

public sealed class InboxServiceTests(ReliableMessagingSqlFixture sqlFixture) : IClassFixture<ReliableMessagingSqlFixture>
{
    [Fact]
    public async Task TryRegisterAsync_WhenTheMessageIsNew_ShouldReturnTrue()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);
        await using var reliableMessagingDbContext = ReliableMessagingDbContext.Create(connectionString);
        var inboxService = new InboxService(reliableMessagingDbContext, new FakeTimeProvider());

        var registered = await inboxService.TryRegisterAsync("fleet.rides-events", Guid.CreateVersion7(), cancellationToken);

        registered.ShouldBeTrue();
    }

    [Fact]
    public async Task TryRegisterAsync_WhenTheConsumerAlreadyHandledTheMessage_ShouldReturnFalse()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);
        var messageId = Guid.CreateVersion7();
        await RegisterAndSaveAsync(connectionString, "fleet.rides-events", messageId, cancellationToken);
        await using var reliableMessagingDbContext = ReliableMessagingDbContext.Create(connectionString);
        var inboxService = new InboxService(reliableMessagingDbContext, new FakeTimeProvider());

        var registered = await inboxService.TryRegisterAsync("fleet.rides-events", messageId, cancellationToken);

        registered.ShouldBeFalse();
    }

    [Fact]
    public async Task TryRegisterAsync_WhenAnotherConsumerHandledTheMessage_ShouldReturnTrue()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);
        var messageId = Guid.CreateVersion7();
        await RegisterAndSaveAsync(connectionString, "billing.rides-events", messageId, cancellationToken);
        await using var reliableMessagingDbContext = ReliableMessagingDbContext.Create(connectionString);
        var inboxService = new InboxService(reliableMessagingDbContext, new FakeTimeProvider());

        var registered = await inboxService.TryRegisterAsync("fleet.rides-events", messageId, cancellationToken);

        registered.ShouldBeTrue();
    }

    [Fact]
    public async Task TryRegisterAsync_WhenTwoDeliveriesRace_ShouldFailTheSecondSaveAndKeepASingleEffect()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);
        var messageId = Guid.CreateVersion7();
        await using var firstContext = ReliableMessagingDbContext.Create(connectionString);
        await using var secondContext = ReliableMessagingDbContext.Create(connectionString);
        var firstInbox = new InboxService(firstContext, new FakeTimeProvider());
        var secondInbox = new InboxService(secondContext, new FakeTimeProvider());

        // Both read the inbox before either saves, as two replicas that got the same message.
        var firstIsNew = await firstInbox.TryRegisterAsync("fleet.rides-events", messageId, cancellationToken);
        var secondIsNew = await secondInbox.TryRegisterAsync("fleet.rides-events", messageId, cancellationToken);
        firstContext.Effects.Add(new Effect(Guid.CreateVersion7(), messageId));
        secondContext.Effects.Add(new Effect(Guid.CreateVersion7(), messageId));
        await firstContext.SaveChangesAsync(cancellationToken);

        firstIsNew.ShouldBeTrue();
        secondIsNew.ShouldBeTrue();
        await Should.ThrowAsync<DbUpdateException>(() => secondContext.SaveChangesAsync(cancellationToken));
        await using var readContext = ReliableMessagingDbContext.Create(connectionString);
        (await readContext.Effects.CountAsync(cancellationToken)).ShouldBe(1);
    }

    private static async Task RegisterAndSaveAsync(
        string connectionString,
        string consumer,
        Guid messageId,
        CancellationToken cancellationToken)
    {
        await using var reliableMessagingDbContext = ReliableMessagingDbContext.Create(connectionString);
        var inboxService = new InboxService(reliableMessagingDbContext, new FakeTimeProvider());

        await inboxService.TryRegisterAsync(consumer, messageId, cancellationToken);
        await reliableMessagingDbContext.SaveChangesAsync(cancellationToken);
    }
}
