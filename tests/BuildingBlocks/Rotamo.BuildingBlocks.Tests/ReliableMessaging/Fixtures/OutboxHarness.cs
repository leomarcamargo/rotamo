using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fakes;
using Rotamo.Contracts.Events.Rides;
using Rotamo.Infrastructure.Core.Correlations;
using Rotamo.Infrastructure.CrossCutting.Messaging.Options;
using Rotamo.Infrastructure.CrossCutting.Messaging.Outbox;
using Rotamo.Infrastructure.CrossCutting.Messaging.Records;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Options;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing.Abstractions;

namespace Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fixtures;

/// <summary>The outbox of one test: a writer over the context, and a publisher over a fake broker.</summary>
internal sealed class OutboxHarness : IAsyncDisposable
{
    private readonly string _connectionString;
    private readonly ServiceProvider _serviceProvider;

    public OutboxHarness(
        string connectionString,
        RecordingEventPublisher recordingEventPublisher,
        FakeTimeProvider fakeTimeProvider,
        Action<OutboxOptions>? configure = null)
    {
        _connectionString = connectionString;
        TimeProvider = fakeTimeProvider;
        OutgoingMessageFactory = new OutgoingMessageFactory(
            Options.Create(new MessagingOptions { Source = "tests" }),
            new CorrelationContext(),
            fakeTimeProvider);

        var outboxOptions = new OutboxOptions();
        configure?.Invoke(outboxOptions);

        var services = new ServiceCollection();
        services.AddDbContext<ReliableMessagingDbContext>(options => options.UseSqlServer(connectionString));
        services.AddSingleton<IEventPublisher>(recordingEventPublisher);
        _serviceProvider = services.BuildServiceProvider();

        Publisher = new OutboxPublisher<ReliableMessagingDbContext>(
            _serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(outboxOptions),
            fakeTimeProvider,
            NullLogger<OutboxPublisher<ReliableMessagingDbContext>>.Instance);
    }

    public TimeProvider TimeProvider { get; }

    public IOutgoingMessageFactory OutgoingMessageFactory { get; }

    public OutboxPublisher<ReliableMessagingDbContext> Publisher { get; }

    /// <summary>Creates a context over the database of the test. The caller disposes it.</summary>
    /// <returns>A new context.</returns>
    public ReliableMessagingDbContext CreateContext() => ReliableMessagingDbContext.Create(_connectionString);

    /// <summary>Creates the writer of the outbox over a context.</summary>
    /// <param name="reliableMessagingDbContext">The context of the unit of work.</param>
    /// <returns>The writer.</returns>
    public OutboxWriter CreateWriter(ReliableMessagingDbContext reliableMessagingDbContext) =>
        new(reliableMessagingDbContext, OutgoingMessageFactory, TimeProvider);

    /// <summary>Writes one ride event to the outbox and saves it.</summary>
    /// <param name="subject">The identifier of the aggregate.</param>
    /// <param name="aggregateVersion">The version of the aggregate.</param>
    /// <param name="cancellationToken">Cancels the save.</param>
    /// <returns>The identifier of the message.</returns>
    public async Task<Guid> EnqueueAsync(
        string subject,
        long aggregateVersion,
        CancellationToken cancellationToken)
    {
        await using var reliableMessagingDbContext = CreateContext();
        var outboxWriter = CreateWriter(reliableMessagingDbContext);

        outboxWriter.Enqueue(NewRideRequested(), subject, aggregateVersion);
        await reliableMessagingDbContext.SaveChangesAsync(cancellationToken);

        return reliableMessagingDbContext.ChangeTracker.Entries<OutboxMessage>().Single().Entity.Id;
    }

    public static RideRequested NewRideRequested() =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));

    public ValueTask DisposeAsync() => _serviceProvider.DisposeAsync();
}
