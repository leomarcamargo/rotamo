namespace Rotamo.Setup.Tests.Brokers;

/// <summary>The queues with their arguments and the bindings of the broker, to compare two runs of the Setup.</summary>
/// <param name="Queues">One text per queue, with its name and arguments.</param>
/// <param name="Bindings">One text per binding, with its exchange, queue and routing key.</param>
internal sealed record TopologySnapshot(
    IReadOnlyList<string> Queues,
    IReadOnlyList<string> Bindings)
{
    public bool Equals(TopologySnapshot? other) =>
        other is not null && Queues.SequenceEqual(other.Queues) && Bindings.SequenceEqual(other.Bindings);

    public override int GetHashCode() => HashCode.Combine(Queues.Count, Bindings.Count);
}
