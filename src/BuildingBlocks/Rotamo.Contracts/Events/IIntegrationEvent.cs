namespace Rotamo.Contracts.Events;

/// <summary>A versioned integration event published by one bounded context through its exchange.</summary>
public interface IIntegrationEvent
{
    /// <summary>The exchange of the context that publishes the event.</summary>
    static abstract string Exchange { get; }

    /// <summary>The versioned event type, such as <c>ride.finished.v1</c>. It is also the routing key.</summary>
    static abstract string Type { get; }
}
