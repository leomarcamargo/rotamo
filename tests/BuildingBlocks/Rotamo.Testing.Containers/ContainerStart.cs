namespace Rotamo.Testing.Containers;

/// <summary>
/// Starts a container that can fail while it starts. A container that exits during its start (SQL Server on a loaded CI
/// runner sometimes does) is disposed and replaced, up to a number of attempts, so one crash does not fail every test of a
/// fixture.
/// </summary>
public static class ContainerStart
{
    /// <summary>The number of attempts used by <see cref="SqlServerContainers"/>.</summary>
    public const int DefaultAttempts = 3;

    /// <summary>The wait between two attempts used by <see cref="SqlServerContainers"/>.</summary>
    public static readonly TimeSpan DefaultDelay = TimeSpan.FromSeconds(3);

    /// <summary>Creates and starts a container, trying again when the start throws.</summary>
    /// <typeparam name="TContainer">The type of the container.</typeparam>
    /// <param name="create">Creates a new, not started container for each attempt.</param>
    /// <param name="start">Starts the container.</param>
    /// <param name="attempts">How many times to try before the last error is thrown.</param>
    /// <param name="delay">How long to wait before the next attempt.</param>
    /// <param name="cancellationToken">Cancels the wait and the attempts.</param>
    /// <returns>The started container. The caller disposes it.</returns>
    public static async Task<TContainer> StartAsync<TContainer>(
        Func<TContainer> create,
        Func<TContainer, CancellationToken, Task> start,
        int attempts,
        TimeSpan delay,
        CancellationToken cancellationToken = default)
        where TContainer : IAsyncDisposable
    {
        ArgumentNullException.ThrowIfNull(create);
        ArgumentNullException.ThrowIfNull(start);
        ArgumentOutOfRangeException.ThrowIfLessThan(attempts, 1);

        for (var attempt = 1; ; attempt++)
        {
            var container = create();

            try
            {
                await start(container, cancellationToken);
                return container;
            }
            catch (Exception) when (attempt < attempts && !cancellationToken.IsCancellationRequested)
            {
                await container.DisposeAsync();
                await Task.Delay(delay, cancellationToken);
            }
            catch
            {
                await container.DisposeAsync();
                throw;
            }
        }
    }
}
