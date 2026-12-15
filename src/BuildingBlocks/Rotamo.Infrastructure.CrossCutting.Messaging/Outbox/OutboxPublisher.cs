using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Rotamo.Infrastructure.CrossCutting.Messaging.Options;
using Rotamo.Infrastructure.CrossCutting.Messaging.Records;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing.Abstractions;

namespace Rotamo.Infrastructure.CrossCutting.Messaging.Outbox;

/// <summary>
/// Publishes the messages of the outbox. Each cycle reads a batch with <c>UPDLOCK, READPAST, ROWLOCK</c>, so replicas
/// never take the same rows, publishes each message with confirmation and only then marks it as published. If the
/// process stops after a confirmation and before the commit the message goes out again, so delivery is at least once and
/// the consumers use the inbox (ADR 0031).
/// </summary>
/// <typeparam name="TContext">The context of the service that owns the outbox.</typeparam>
/// <param name="serviceScopeFactory">Creates the scope of each cycle.</param>
/// <param name="options">The publisher settings.</param>
/// <param name="timeProvider">The clock and the timer.</param>
/// <param name="logger">The logger.</param>
internal sealed partial class OutboxPublisher<TContext>(
    IServiceScopeFactory serviceScopeFactory,
    IOptions<OutboxOptions> options,
    TimeProvider timeProvider,
    ILogger<OutboxPublisher<TContext>> logger) : BackgroundService
    where TContext : DbContext
{
    private static readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(1);

    private DateTimeOffset? _lastCleanup;

    /// <summary>Publishes one batch.</summary>
    /// <param name="cancellationToken">Cancelled when the host stops.</param>
    /// <returns>How many messages the broker confirmed.</returns>
    internal async Task<int> PublishPendingAsync(CancellationToken cancellationToken)
    {
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TContext>();
        var eventPublisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();
        var executionStrategy = dbContext.Database.CreateExecutionStrategy();

        return await executionStrategy.ExecuteAsync(() => PublishBatchAsync(dbContext, eventPublisher, cancellationToken));
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var periodicTimer = new PeriodicTimer(options.Value.PollingInterval, timeProvider);

        do
        {
            try
            {
                await PublishPendingAsync(stoppingToken);
                await DeletePublishedAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogCycleFailed(exception);
            }
        }
        while (await periodicTimer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task<int> PublishBatchAsync(
        TContext dbContext,
        IEventPublisher eventPublisher,
        CancellationToken cancellationToken)
    {
        dbContext.ChangeTracker.Clear();

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var outboxMessages = await dbContext.Set<OutboxMessage>()
            .FromSqlRaw(BuildSelectBatchSql(dbContext), options.Value.BatchSize)
            .AsTracking()
            .ToListAsync(cancellationToken);

        var published = 0;

        foreach (var outboxMessage in outboxMessages)
        {
            try
            {
                await eventPublisher.PublishAsync(outboxMessage.ToOutgoingMessage(), cancellationToken);
                outboxMessage.MarkPublished(timeProvider.GetUtcNow());
                published++;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                // The message stays pending and the next one still goes out: order is kept per aggregate by the
                // version of the envelope, not across the whole outbox.
                outboxMessage.RegisterFailure(exception.Message);
                LogPublishFailed(
                    exception,
                    outboxMessage.Id,
                    outboxMessage.Type,
                    outboxMessage.Attempts);
            }
        }

        // What the broker confirmed is saved even when the host is stopping, so it is not sent again.
        await dbContext.SaveChangesAsync(CancellationToken.None);
        await transaction.CommitAsync(CancellationToken.None);

        return published;
    }

    internal async Task DeletePublishedAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        if (_lastCleanup is { } lastCleanup && now - lastCleanup < _cleanupInterval)
            return;

        _lastCleanup = now;

        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TContext>();
        var limit = now - options.Value.Retention;

        await dbContext.Set<OutboxMessage>()
            .Where(outboxMessage => outboxMessage.PublishedAt != null && outboxMessage.PublishedAt < limit)
            .ExecuteDeleteAsync(cancellationToken);
    }

    // The table name comes from the model of the service (it can have a schema), never from input.
    private static string BuildSelectBatchSql(DbContext dbContext)
    {
        var entityType = dbContext.Model.FindEntityType(typeof(OutboxMessage))
            ?? throw new InvalidOperationException("The model does not include the outbox. Call ApplyMessaging in OnModelCreating.");

        var tableName = entityType.GetTableName();
        var schema = entityType.GetSchema();
        var table = schema is null ? $"[{tableName}]" : $"[{schema}].[{tableName}]";

#pragma warning disable EF1002 // The only interpolated value is the table name taken from the model.
        return $"SELECT TOP ({{0}}) * FROM {table} WITH (UPDLOCK, READPAST, ROWLOCK) WHERE [PublishedAt] IS NULL ORDER BY [CreatedAt]";
#pragma warning restore EF1002
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The outbox cycle failed. It will be tried again.")]
    private partial void LogCycleFailed(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not publish outbox message {MessageId} of type {Type} (attempt {Attempts}).")]
    private partial void LogPublishFailed(
        Exception exception,
        Guid messageId,
        string type,
        int attempts);
}
