namespace Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fakes;

/// <summary>The business effect of a message in the tests: one row per message that was applied.</summary>
/// <param name="id">The identifier of the row.</param>
/// <param name="messageId">The message that caused it.</param>
internal sealed class Effect(
    Guid id,
    Guid messageId)
{
    public Guid Id { get; } = id;

    public Guid MessageId { get; } = messageId;
}
