using System.Collections.Concurrent;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Consuming.Abstractions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;

namespace Rotamo.BuildingBlocks.Tests.Messaging.Fakes;

/// <summary>Keeps the parked messages in memory, and can fail a number of times first, as a database that is down.</summary>
public sealed class RecordingDeadLetterWriter : IDeadLetterWriter
{
    private readonly ConcurrentQueue<DeadLetterMessage> _written = new();
    private int _failuresRemaining;

    /// <summary>Gets the messages that were stored.</summary>
    public IReadOnlyList<DeadLetterMessage> Written => [.. _written];

    /// <summary>Makes the next <paramref name="count"/> writes fail.</summary>
    /// <param name="count">How many writes fail.</param>
    public void FailNext(int count) => _failuresRemaining = count;

    public Task WriteAsync(
        DeadLetterMessage message,
        CancellationToken cancellationToken)
    {
        var remaining = Interlocked.Decrement(ref _failuresRemaining);

        if (remaining >= 0)
            throw new InvalidOperationException("The database is down.");

        _written.Enqueue(message);
        return Task.CompletedTask;
    }
}
