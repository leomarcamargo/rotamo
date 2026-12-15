using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Application.Core.Messaging.Abstractions;
using Rotamo.BuildingBlocks.Tests.Messaging.Fixtures;
using Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fakes;
using Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fixtures;
using Rotamo.Contracts.Topologies;
using Rotamo.Infrastructure.CrossCutting.Messaging.Records;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing.Abstractions;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.ReliableMessaging.Flows;

/// <summary>The whole path with real SQL Server and RabbitMQ: outbox, broker, consumer, inbox and dead letters.</summary>
public sealed class ReliableMessagingFlowTests(
    ReliableMessagingSqlFixture sqlFixture,
    MessagingFixture messagingFixture) : IClassFixture<ReliableMessagingSqlFixture>, IClassFixture<MessagingFixture>
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task Enqueue_WhenAnEventIsEnqueued_ShouldReachTheConsumerAndApplyItsEffectOnce()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await messagingFixture.PurgeAsync(cancellationToken);
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);
        var handlerCounter = new HandlerCounter();
        await using var reliableMessagingHost = await ReliableMessagingHost.StartAsync(messagingFixture, connectionString, handlerCounter, cancellationToken);

        await EnqueueRideRequestedAsync(reliableMessagingHost, cancellationToken);

        await Poll.UntilAsync(() => handlerCounter.Deliveries == 1, _timeout);
        CountEffects(connectionString).ShouldBe(1);
        await using var readContext = ReliableMessagingDbContext.Create(connectionString);
        var outboxMessage = await readContext.Set<OutboxMessage>().SingleAsync(cancellationToken);
        outboxMessage.PublishedAt.ShouldNotBeNull();
        (await readContext.Set<InboxMessage>().SingleAsync(cancellationToken)).MessageId.ShouldBe(outboxMessage.Id);
    }

    [Fact]
    public async Task Enqueue_WhenTheBrokerDeliversTheSameMessageAgain_ShouldApplyASingleEffect()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await messagingFixture.PurgeAsync(cancellationToken);
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);
        var handlerCounter = new HandlerCounter();
        await using var reliableMessagingHost = await ReliableMessagingHost.StartAsync(messagingFixture, connectionString, handlerCounter, cancellationToken);
        await EnqueueRideRequestedAsync(reliableMessagingHost, cancellationToken);
        await Poll.UntilAsync(() => handlerCounter.Deliveries == 1, _timeout);

        await using var readContext = ReliableMessagingDbContext.Create(connectionString);
        var repeated = (await readContext.Set<OutboxMessage>().SingleAsync(cancellationToken)).ToOutgoingMessage();
        var eventPublisher = reliableMessagingHost.Services.GetRequiredService<IEventPublisher>();
        await eventPublisher.PublishAsync(repeated, cancellationToken);
        await eventPublisher.PublishAsync(repeated, cancellationToken);

        await Poll.UntilAsync(() => handlerCounter.Deliveries == 3, _timeout);
        CountEffects(connectionString).ShouldBe(1);
    }

    [Fact]
    public async Task Enqueue_WhenTheHandlerFailsForGood_ShouldParkTheMessageInTheDeadLettersTable()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await messagingFixture.PurgeAsync(cancellationToken);
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);
        var handlerCounter = new HandlerCounter { FailPermanently = true };
        await using var reliableMessagingHost = await ReliableMessagingHost.StartAsync(messagingFixture, connectionString, handlerCounter, cancellationToken);

        await EnqueueRideRequestedAsync(reliableMessagingHost, cancellationToken);

        await Poll.UntilAsync(() => CountDeadLetters(connectionString) == 1, _timeout);
        await using var readContext = ReliableMessagingDbContext.Create(connectionString);
        var deadLetter = await readContext.Set<DeadLetter>().SingleAsync(cancellationToken);
        deadLetter.Queue.ShouldBe(QueueNames.FleetRidesEvents);
        deadLetter.Type.ShouldBe("ride.requested.v1");
        deadLetter.Error.ShouldContain("The message cannot be handled.");
        CountEffects(connectionString).ShouldBe(0);
    }

    private static async Task EnqueueRideRequestedAsync(
        ReliableMessagingHost reliableMessagingHost,
        CancellationToken cancellationToken)
    {
        await using var scope = reliableMessagingHost.Services.CreateAsyncScope();
        var reliableMessagingDbContext = scope.ServiceProvider.GetRequiredService<ReliableMessagingDbContext>();
        var outbox = scope.ServiceProvider.GetRequiredService<IOutbox>();

        outbox.Enqueue(OutboxHarness.NewRideRequested(), "ride-1", 1);
        await reliableMessagingDbContext.SaveChangesAsync(cancellationToken);
    }

    private static int CountEffects(string connectionString)
    {
        using var reliableMessagingDbContext = ReliableMessagingDbContext.Create(connectionString);
        return reliableMessagingDbContext.Effects.Count();
    }

    private static int CountDeadLetters(string connectionString)
    {
        using var reliableMessagingDbContext = ReliableMessagingDbContext.Create(connectionString);
        return reliableMessagingDbContext.Set<DeadLetter>().Count();
    }
}
