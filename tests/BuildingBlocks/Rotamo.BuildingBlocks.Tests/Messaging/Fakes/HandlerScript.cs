using System.Collections.Concurrent;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;

namespace Rotamo.BuildingBlocks.Tests.Messaging.Fakes;

/// <summary>Records what the handler received and decides how it fails. Shared by every scope of a test.</summary>
public sealed class HandlerScript
{
    private readonly ConcurrentQueue<(IncomingMessage Message, Guid HandlerId)> _handled = new();

    /// <summary>Gets or sets what the handler throws for a message, or <see langword="null"/> to succeed.</summary>
    public Func<IncomingMessage, Exception?> Failure { get; set; } = _ => null;

    /// <summary>Gets the messages the handler received, with the id of the handler instance that took each.</summary>
    public IReadOnlyList<(IncomingMessage Message, Guid HandlerId)> Handled => [.. _handled];

    /// <summary>Gets the activity that was current while the handler ran, for the last message.</summary>
    public System.Diagnostics.Activity? LastActivity { get; private set; }

    public void Record(
        IncomingMessage message,
        Guid handlerId)
    {
        LastActivity = System.Diagnostics.Activity.Current;
        _handled.Enqueue((message, handlerId));
    }
}
