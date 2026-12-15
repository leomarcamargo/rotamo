namespace Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fakes;

/// <summary>Counts the deliveries the handler finished and decides whether it refuses them for good.</summary>
internal sealed class HandlerCounter
{
    private int _deliveries;

    /// <summary>Gets how many messages reached the handler, repeated ones included.</summary>
    public int Deliveries => Volatile.Read(ref _deliveries);

    /// <summary>Gets or sets whether the handler throws a permanent error.</summary>
    public bool FailPermanently { get; set; }

    /// <summary>Counts one delivery.</summary>
    public void Count() => Interlocked.Increment(ref _deliveries);
}
