namespace Rotamo.Contracts.Topologies;

/// <summary>
/// The broker topology declared up front by <c>Rotamo.Setup</c>: exchanges, queues and the bindings between them.
/// </summary>
/// <param name="Exchanges">The exchanges to declare.</param>
/// <param name="Queues">The queues to declare.</param>
/// <param name="Bindings">The bindings to declare.</param>
public sealed record TopologyCatalog(
    IReadOnlyList<ExchangeDefinition> Exchanges,
    IReadOnlyList<QueueDefinition> Queues,
    IReadOnlyList<BindingDefinition> Bindings)
{
    /// <summary>A catalog with no entries, for hosts that declare nothing.</summary>
    public static TopologyCatalog Empty { get; } = new([], [], []);
}
