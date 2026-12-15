using System.Diagnostics;
using System.Globalization;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Rotamo.Contracts.Events;
using Rotamo.Infrastructure.Core.Correlations;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Consuming.Abstractions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Diagnostics;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Exceptions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Options;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing.Abstractions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Retries;

namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Consuming;

/// <summary>
/// Reads one queue with manual acknowledgement and hands each message to <typeparamref name="THandler"/> in its own
/// scope. A transient failure sends the message to the next delay queue and acknowledges the original. A permanent
/// failure, or the end of the delays, parks the message through <see cref="IDeadLetterWriter"/> and acknowledges it.
/// When the retry or the dead-letter write itself fails, the message is not acknowledged and returns to its queue.
/// </summary>
/// <typeparam name="THandler">The handler of the queue.</typeparam>
internal sealed partial class MessageConsumer<THandler>(
    ConsumerOptions consumerOptions,
    IConnection connection,
    IConfirmedPublisher confirmedPublisher,
    IServiceScopeFactory serviceScopeFactory,
    ICorrelationContext correlationContext,
    ILogger<MessageConsumer<THandler>> logger) : BackgroundService
    where THandler : class, IMessageHandler
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: false,
            publisherConfirmationTrackingEnabled: false,
            consumerDispatchConcurrency: consumerOptions.ConcurrentMessages);

        await using var channel = await connection.CreateChannelAsync(channelOptions, stoppingToken);
        await channel.BasicQosAsync(0, consumerOptions.PrefetchCount, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, args) => ReceiveAsync(channel, args, stoppingToken);

        await channel.BasicConsumeAsync(consumerOptions.Queue, false, consumer, stoppingToken);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // The host is stopping.
        }
    }

    private async Task ReceiveAsync(
        IChannel channel,
        BasicDeliverEventArgs args,
        CancellationToken cancellationToken)
    {
        try
        {
            await ProcessAsync(args, cancellationToken);
            await channel.BasicAckAsync(args.DeliveryTag, false, CancellationToken.None);
        }
        catch (Exception exception)
        {
            LogRequeued(exception, args.DeliveryTag, consumerOptions.Queue);

            await RequeueAsync(channel, args.DeliveryTag);
        }
    }

    private async Task RequeueAsync(
        IChannel channel,
        ulong deliveryTag)
    {
        try
        {
            await channel.BasicNackAsync(deliveryTag, false, true, CancellationToken.None);
        }
        catch (Exception exception)
        {
            // The channel is gone; the broker requeues what it did not receive an ack for.
            LogNackFailed(exception, deliveryTag);
        }
    }

    private async Task ProcessAsync(
        BasicDeliverEventArgs args,
        CancellationToken cancellationToken)
    {
        var body = args.Body.ToArray();
        var headers = ReadHeaders(args.BasicProperties);
        var attempt = ReadAttempt(headers);
        var envelope = TryReadEnvelope(headers, out var envelopeError);

        var parent = MessagingDiagnostics.ParseTraceparent(envelope?.Traceparent);

        using var activity = parent == default
            ? MessagingDiagnostics.Source.StartActivity($"{consumerOptions.Queue} process", ActivityKind.Consumer)
            : MessagingDiagnostics.Source.StartActivity($"{consumerOptions.Queue} process", ActivityKind.Consumer, parent);

        MessagingDiagnostics.Describe(
            activity,
            consumerOptions.Queue,
            args.RoutingKey,
            "process",
            envelope?.Id.ToString());

        if (envelope is null)
        {
            await DeadLetterAsync(null, body, envelopeError!, attempt, cancellationToken);
            return;
        }

        using var correlation = correlationContext.BeginScope(envelope.CorrelationId);

        try
        {
            await using var scope = serviceScopeFactory.CreateAsyncScope();
            var handler = scope.ServiceProvider.GetRequiredService<THandler>();

            await handler.HandleAsync(
                new IncomingMessage(envelope, body, consumerOptions.Queue, attempt),
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (PermanentMessageException exception)
        {
            MessagingDiagnostics.Fail(activity, exception);
            await DeadLetterAsync(envelope, body, Describe(exception), attempt, cancellationToken);
        }
        catch (Exception exception)
        {
            MessagingDiagnostics.Fail(activity, exception);
            await RetryAsync(args, envelope, body, exception, attempt, cancellationToken);
        }
    }

    private async Task RetryAsync(
        BasicDeliverEventArgs args,
        EventEnvelope envelope,
        byte[] body,
        Exception exception,
        int attempt,
        CancellationToken cancellationToken)
    {
        var delayQueue = RetryRouter.NextDelayQueue(consumerOptions.Queue, attempt);

        if (delayQueue is null)
        {
            await DeadLetterAsync(envelope, body, Describe(exception), attempt, cancellationToken);
            return;
        }

        LogRetrying(exception, envelope.Id, attempt, delayQueue);

        var headers = ReadHeaders(args.BasicProperties);
        headers[MessagingHeaders.Attempt] = (attempt + 1).ToString(CultureInfo.InvariantCulture);

        var properties = new BasicProperties
        {
            MessageId = args.BasicProperties.MessageId,
            CorrelationId = args.BasicProperties.CorrelationId,
            Type = args.BasicProperties.Type,
            ContentType = args.BasicProperties.ContentType,
            DeliveryMode = DeliveryModes.Persistent,
            Timestamp = args.BasicProperties.Timestamp,
            Headers = headers,
        };

        await confirmedPublisher.PublishAsync(string.Empty, delayQueue, properties, body, cancellationToken);
    }

    private async Task DeadLetterAsync(
        EventEnvelope? envelope,
        byte[] body,
        string error,
        int attempt,
        CancellationToken cancellationToken)
    {
        LogDeadLettered(envelope?.Id, consumerOptions.Queue, error);

        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var deadLetterWriter = scope.ServiceProvider.GetRequiredService<IDeadLetterWriter>();

        await deadLetterWriter.WriteAsync(
            new DeadLetterMessage(consumerOptions.Queue, envelope, body, error, attempt),
            cancellationToken);
    }

    private static string Describe(Exception exception) => $"{exception.GetType().Name}: {exception.Message}";

    private static Dictionary<string, object?> ReadHeaders(IReadOnlyBasicProperties properties) =>
        properties.Headers is null
            ? []
            : new Dictionary<string, object?>(properties.Headers);

    private static int ReadAttempt(Dictionary<string, object?> headers)
    {
        if (!headers.TryGetValue(MessagingHeaders.Attempt, out var value))
            return 0;

        var text = value is byte[] bytes ? Encoding.UTF8.GetString(bytes) : Convert.ToString(value, CultureInfo.InvariantCulture);

        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var attempt) ? attempt : 0;
    }

    private static EventEnvelope? TryReadEnvelope(
        Dictionary<string, object?> headers,
        out string? error)
    {
        try
        {
            error = null;
            return EventEnvelope.FromHeaders(headers);
        }
        catch (FormatException exception)
        {
            error = $"The envelope is invalid: {exception.Message}";
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Message {DeliveryTag} of {Queue} goes back to the queue.")]
    private partial void LogRequeued(
        Exception exception,
        ulong deliveryTag,
        string queue);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Could not nack message {DeliveryTag}.")]
    private partial void LogNackFailed(
        Exception exception,
        ulong deliveryTag);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Message {MessageId} failed on attempt {Attempt}; it waits in {DelayQueue}.")]
    private partial void LogRetrying(
        Exception exception,
        Guid messageId,
        int attempt,
        string delayQueue);

    [LoggerMessage(Level = LogLevel.Error, Message = "Message {MessageId} of {Queue} is parked as a dead letter: {Error}")]
    private partial void LogDeadLettered(
        Guid? messageId,
        string queue,
        string error);
}
