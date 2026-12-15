using Rotamo.Application.Core.Messaging.Abstractions;

namespace Rotamo.Rides.UnitTests.Fakes;

/// <summary>An inbox that remembers the messages it registered, as the table does.</summary>
public sealed class FakeInbox : IInbox
{
    private readonly HashSet<(string Consumer, Guid MessageId)> _registered = [];

    public Task<bool> TryRegisterAsync(
        string consumer,
        Guid messageId,
        CancellationToken cancellationToken) =>
        Task.FromResult(_registered.Add((consumer, messageId)));
}
