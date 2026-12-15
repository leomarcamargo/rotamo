using System.Collections.Concurrent;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing.Abstractions;

namespace Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fakes;

/// <summary>Records what is published. It can be slow, and it can refuse some messages as a broker that is down.</summary>
internal sealed class RecordingEventPublisher : IEventPublisher
{
    private readonly ConcurrentQueue<OutgoingMessage> _published = new();

    /// <summary>Gets the messages the broker confirmed, in order.</summary>
    public IReadOnlyList<OutgoingMessage> Published => [.. _published];

    /// <summary>Gets or sets how long each publication takes.</summary>
    public TimeSpan Delay { get; set; }

    /// <summary>Gets or sets the messages that fail.</summary>
    public Func<OutgoingMessage, bool> FailWhen { get; set; } = _ => false;

    public async Task PublishAsync(
        OutgoingMessage message,
        CancellationToken cancellationToken)
    {
        if (Delay > TimeSpan.Zero)
            await Task.Delay(Delay, cancellationToken);

        if (FailWhen(message))
            throw new InvalidOperationException("The broker is down.");

        _published.Enqueue(message);
    }
}
