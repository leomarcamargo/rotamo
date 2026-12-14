using Rotamo.BuildingBlocks.Tests.Fakes;
using Rotamo.Testing.Containers;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.Containers;

public sealed class ContainerStartTests
{
    [Fact]
    public async Task StartAsync_WhenTheFirstAttemptWorks_ShouldCreateOneResource()
    {
        var created = new List<FakeStartableResource>();

        var resource = await ContainerStart.StartAsync(
            () => Create(created),
            (candidate, _) => Start(candidate, failing: 0),
            attempts: 3,
            delay: TimeSpan.Zero,
            TestContext.Current.CancellationToken);

        created.Count.ShouldBe(1);
        resource.Started.ShouldBeTrue();
        resource.Disposed.ShouldBeFalse();
    }

    [Fact]
    public async Task StartAsync_WhenAnAttemptFails_ShouldDisposeItAndReturnTheNextOne()
    {
        var created = new List<FakeStartableResource>();

        var resource = await ContainerStart.StartAsync(
            () => Create(created),
            (candidate, _) => Start(candidate, failing: 2),
            attempts: 3,
            delay: TimeSpan.Zero,
            TestContext.Current.CancellationToken);

        created.Count.ShouldBe(3);
        resource.ShouldBeSameAs(created[2]);
        created[0].Disposed.ShouldBeTrue();
        created[1].Disposed.ShouldBeTrue();
        resource.Disposed.ShouldBeFalse();
    }

    [Fact]
    public async Task StartAsync_WhenEveryAttemptFails_ShouldThrowTheLastErrorAndDisposeEveryResource()
    {
        var created = new List<FakeStartableResource>();

        var exception = await Should.ThrowAsync<InvalidOperationException>(() => ContainerStart.StartAsync(
            () => Create(created),
            (candidate, _) => Start(candidate, failing: 10),
            attempts: 3,
            delay: TimeSpan.Zero,
            TestContext.Current.CancellationToken));

        exception.Message.ShouldBe("The container exited while it started (attempt 3).");
        created.Count.ShouldBe(3);
        created.ShouldAllBe(resource => resource.Disposed);
    }

    [Fact]
    public async Task StartAsync_WhenTheCallerCancels_ShouldNotTryAgain()
    {
        var created = new List<FakeStartableResource>();
        using var cancellation = new CancellationTokenSource();

        await Should.ThrowAsync<OperationCanceledException>(() => ContainerStart.StartAsync(
            () => Create(created),
            async (_, token) =>
            {
                await cancellation.CancelAsync();
                token.ThrowIfCancellationRequested();
            },
            attempts: 3,
            delay: TimeSpan.Zero,
            cancellation.Token));

        created.Count.ShouldBe(1);
        created[0].Disposed.ShouldBeTrue();
    }

    [Fact]
    public async Task StartAsync_WhenAttemptsIsLessThanOne_ShouldThrow() =>
        await Should.ThrowAsync<ArgumentOutOfRangeException>(() => ContainerStart.StartAsync(
            () => new FakeStartableResource(),
            (_, _) => Task.CompletedTask,
            attempts: 0,
            delay: TimeSpan.Zero,
            TestContext.Current.CancellationToken));

    private static FakeStartableResource Create(List<FakeStartableResource> created)
    {
        var resource = new FakeStartableResource { Number = created.Count + 1 };
        created.Add(resource);
        return resource;
    }

    // The first "failing" resources throw, the next one starts.
    private static Task Start(
        FakeStartableResource resource,
        int failing)
    {
        if (resource.Number <= failing)
            throw new InvalidOperationException($"The container exited while it started (attempt {resource.Number}).");

        resource.Started = true;
        return Task.CompletedTask;
    }
}
