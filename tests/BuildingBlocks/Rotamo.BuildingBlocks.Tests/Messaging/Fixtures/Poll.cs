namespace Rotamo.BuildingBlocks.Tests.Messaging.Fixtures;

/// <summary>Waits for a condition that another thread makes true, such as a message reaching a handler.</summary>
public static class Poll
{
    public static async Task UntilAsync(
        Func<bool> condition,
        TimeSpan timeout)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        while (!condition())
        {
            if (stopwatch.Elapsed > timeout)
                throw new TimeoutException("The condition did not become true in time.");

            await Task.Delay(50, TestContext.Current.CancellationToken);
        }
    }
}
