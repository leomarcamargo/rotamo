namespace Rotamo.Infrastructure.CrossCutting.Messaging.Options;

/// <summary>Settings of the outbox publisher.</summary>
public sealed class OutboxOptions
{
    /// <summary>Gets or sets how long the publisher waits before it looks for pending messages again.</summary>
    public TimeSpan PollingInterval { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>Gets or sets the most messages read and published in one cycle.</summary>
    public int BatchSize { get; set; } = 100;

    /// <summary>Gets or sets how long a published message is kept before it is deleted.</summary>
    public TimeSpan Retention { get; set; } = TimeSpan.FromDays(7);
}
