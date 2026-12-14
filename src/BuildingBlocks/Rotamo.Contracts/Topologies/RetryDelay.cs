namespace Rotamo.Contracts.Topologies;

/// <summary>One step of the retry ladder: a delay queue named <c>&lt;queue&gt;.retry.&lt;suffix&gt;</c>.</summary>
/// <param name="Suffix">The suffix of the queue name, such as <c>10s</c>.</param>
/// <param name="Delay">How long a message waits in the queue.</param>
public sealed record RetryDelay(
    string Suffix,
    TimeSpan Delay)
{
    /// <summary>The ladder every queue has: 10 seconds, 1 minute and 5 minutes.</summary>
    public static IReadOnlyList<RetryDelay> Defaults { get; } =
    [
        new("10s", TimeSpan.FromSeconds(10)),
        new("1m", TimeSpan.FromMinutes(1)),
        new("5m", TimeSpan.FromMinutes(5)),
    ];

    /// <summary>The name of the delay queue of a queue.</summary>
    /// <param name="queueName">The original queue name.</param>
    /// <returns>The delay queue name.</returns>
    public string QueueName(string queueName) => $"{queueName}.retry.{Suffix}";
}
