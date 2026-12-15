using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Exceptions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing.Abstractions;

namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing;

/// <summary>
/// Publishes over a shared channel with publisher confirms and confirmation tracking. With the <c>mandatory</c> flag,
/// the client throws <see cref="PublishReturnException"/> when the broker returns the message because no queue is
/// bound, and this class reports it as <see cref="UnroutableMessageException"/>.
/// </summary>
internal sealed class ConfirmedPublisher(IConnection connection) : IConfirmedPublisher, IAsyncDisposable
{
    private readonly SemaphoreSlim _channelGate = new(1, 1);
    private IChannel? _channel;

    /// <inheritdoc />
    public async Task PublishAsync(
        string exchange,
        string routingKey,
        BasicProperties properties,
        ReadOnlyMemory<byte> body,
        CancellationToken cancellationToken)
    {
        var channel = await GetChannelAsync(cancellationToken);

        try
        {
            await channel.BasicPublishAsync(
                exchange,
                routingKey,
                mandatory: true,
                properties,
                body,
                cancellationToken);
        }
        catch (PublishReturnException exception)
        {
            var replyText = exception.ReplyText ?? exception.Message;
            throw new UnroutableMessageException(exchange, routingKey, replyText);
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
            await _channel.DisposeAsync();

        _channelGate.Dispose();
    }

    private async Task<IChannel> GetChannelAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true } open)
            return open;

        await _channelGate.WaitAsync(cancellationToken);

        try
        {
            if (_channel is { IsOpen: true } current)
                return current;

            if (_channel is not null)
                await _channel.DisposeAsync();

            var options = new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true);

            _channel = await connection.CreateChannelAsync(options, cancellationToken);

            return _channel;
        }
        finally
        {
            _channelGate.Release();
        }
    }
}
