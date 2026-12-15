namespace Rotamo.Application.Core.Messaging.Abstractions;

/// <summary>
/// The inbox of a consumer. It makes the effect of a message happen once even when the broker delivers the message
/// again (ADR 0031).
/// </summary>
public interface IInbox
{
    /// <summary>
    /// Registers that <paramref name="consumer"/> handles the message, in the current unit of work. The caller applies
    /// the effect only when this returns <see langword="true"/>, and then saves once, so the record and the effect are
    /// committed together. If two deliveries race, the second save fails on the key and the message is retried, and
    /// the retry finds the record and returns <see langword="false"/>.
    /// </summary>
    /// <param name="consumer">The name of the consumer, usually its queue.</param>
    /// <param name="messageId">The identifier of the message, from its envelope.</param>
    /// <param name="cancellationToken">Cancelled when the host stops.</param>
    /// <returns><see langword="false"/> when the consumer already handled the message.</returns>
    Task<bool> TryRegisterAsync(
        string consumer,
        Guid messageId,
        CancellationToken cancellationToken);
}
