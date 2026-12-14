using Testcontainers.RabbitMq;

namespace Rotamo.Testing.Containers;

/// <summary>Starts the RabbitMQ container that the integration tests share the definition of.</summary>
public static class RabbitMqContainers
{
    /// <summary>The image of the RabbitMQ container. A test in the AppHost tests checks that the AppHost uses the same version.</summary>
    public const string Image = "rabbitmq:4.4.1-management";

    /// <summary>The port of the management API, which tests use to read the topology.</summary>
    public const int ManagementPort = 15672;

    /// <summary>Starts a RabbitMQ container, trying again when it fails while it starts.</summary>
    /// <param name="cancellationToken">Cancels the start.</param>
    /// <returns>The started container. The caller disposes it.</returns>
    public static Task<RabbitMqContainer> StartAsync(CancellationToken cancellationToken = default) =>
        ContainerStart.StartAsync(
            () => new RabbitMqBuilder(Image).WithPortBinding(ManagementPort, true).Build(),
            (container, token) => container.StartAsync(token),
            ContainerStart.DefaultAttempts,
            ContainerStart.DefaultDelay,
            cancellationToken);
}
