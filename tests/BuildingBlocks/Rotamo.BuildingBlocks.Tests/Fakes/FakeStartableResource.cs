namespace Rotamo.BuildingBlocks.Tests.Fakes;

/// <summary>A resource that records whether it was started and disposed, standing in for a container.</summary>
public sealed class FakeStartableResource : IAsyncDisposable
{
    public int Number { get; init; }

    public bool Started { get; set; }

    public bool Disposed { get; private set; }

    public ValueTask DisposeAsync()
    {
        Disposed = true;
        return ValueTask.CompletedTask;
    }
}
