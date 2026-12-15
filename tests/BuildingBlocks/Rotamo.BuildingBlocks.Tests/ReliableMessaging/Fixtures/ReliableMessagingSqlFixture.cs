using Microsoft.Data.SqlClient;
using Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fakes;
using Rotamo.Testing.Containers;
using Testcontainers.MsSql;

namespace Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fixtures;

/// <summary>Starts one SQL Server container. Every test gets its own database. Requires Docker.</summary>
public sealed class ReliableMessagingSqlFixture : IAsyncLifetime
{
    private MsSqlContainer? _sqlContainer;

    public async ValueTask InitializeAsync() =>
        _sqlContainer = await SqlServerContainers.StartAsync(TestContext.Current.CancellationToken);

    /// <summary>Creates a database with the business table and the messaging tables.</summary>
    /// <param name="cancellationToken">Cancels the creation.</param>
    /// <returns>The connection string of the new database.</returns>
    public async Task<string> CreateDatabaseAsync(CancellationToken cancellationToken)
    {
        var connectionStringBuilder = new SqlConnectionStringBuilder(_sqlContainer!.GetConnectionString())
        {
            InitialCatalog = $"messaging_{Guid.NewGuid():N}",
        };
        var connectionString = connectionStringBuilder.ConnectionString;

        await using var reliableMessagingDbContext = ReliableMessagingDbContext.Create(connectionString);
        await reliableMessagingDbContext.Database.EnsureCreatedAsync(cancellationToken);

        return connectionString;
    }

    public async ValueTask DisposeAsync()
    {
        if (_sqlContainer is not null)
            await _sqlContainer.DisposeAsync();
    }
}
