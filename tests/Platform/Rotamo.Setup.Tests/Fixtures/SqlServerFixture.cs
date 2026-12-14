using Rotamo.Testing.Containers;
using Testcontainers.MsSql;

namespace Rotamo.Setup.Tests.Fixtures;

/// <summary>Starts one SQL Server container for all the tests of a class, so each test does not start its own. Requires Docker.</summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private MsSqlContainer? _sqlContainer;

    /// <summary>Gets the connection string of the container, with the administrator login.</summary>
    public string ConnectionString => _sqlContainer!.GetConnectionString();

    public async ValueTask InitializeAsync() => _sqlContainer = await SqlServerContainers.StartAsync();

    public async ValueTask DisposeAsync()
    {
        if (_sqlContainer is not null)
            await _sqlContainer.DisposeAsync();
    }
}
