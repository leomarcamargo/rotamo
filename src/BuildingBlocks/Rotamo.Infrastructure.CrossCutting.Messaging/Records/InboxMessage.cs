namespace Rotamo.Infrastructure.CrossCutting.Messaging.Records;

/// <summary>
/// Proof that a consumer handled a message. The key is the consumer and the message, so the same message can still be
/// handled once by each consumer.
/// </summary>
internal sealed class InboxMessage
{
    // For EF Core.
    private InboxMessage()
    {
    }

    /// <summary>Gets the name of the consumer.</summary>
    public string Consumer { get; private set; } = string.Empty;

    /// <summary>Gets the identifier of the message.</summary>
    public Guid MessageId { get; private set; }

    /// <summary>Gets when the consumer handled the message.</summary>
    public DateTimeOffset ProcessedAt { get; private set; }

    /// <summary>Creates the record.</summary>
    /// <param name="consumer">The name of the consumer.</param>
    /// <param name="messageId">The identifier of the message.</param>
    /// <param name="processedAt">The current time.</param>
    /// <returns>The record.</returns>
    public static InboxMessage Create(
        string consumer,
        Guid messageId,
        DateTimeOffset processedAt) =>
        new()
        {
            Consumer = consumer,
            MessageId = messageId,
            ProcessedAt = processedAt,
        };
}
