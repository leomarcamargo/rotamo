using Testcontainers.MsSql;

namespace Rotamo.Testing.Containers;

/// <summary>Starts the SQL Server container that the integration tests share the definition of.</summary>
public static class SqlServerContainers
{
    /// <summary>The image of the SQL Server container. A test in the AppHost tests checks that the AppHost uses the same version.</summary>
    public const string Image = "mcr.microsoft.com/mssql/server:2025-CU9-ubuntu-24.04";

    /// <summary>Starts a SQL Server container, trying again when it exits while it starts.</summary>
    /// <param name="cancellationToken">Cancels the start.</param>
    /// <returns>The started container. The caller disposes it.</returns>
    public static Task<MsSqlContainer> StartAsync(CancellationToken cancellationToken = default) =>
        ContainerStart.StartAsync(
            () => new MsSqlBuilder(Image).Build(),
            (container, token) => container.StartAsync(token),
            ContainerStart.DefaultAttempts,
            ContainerStart.DefaultDelay,
            cancellationToken);
}
