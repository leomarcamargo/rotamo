using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rotamo.Setup.Abstractions;
using Rotamo.Setup.Extensions;
using Shouldly;
using Rotamo.Testing.Containers;
using Testcontainers.MsSql;

namespace Rotamo.Setup.Tests.Migrations;

/// <summary>Runs the registered service migrations against a real SQL Server container. Requires Docker.</summary>
public sealed class ServiceMigrationTests : IAsyncLifetime
{
    private MsSqlContainer _sqlContainer = null!;

    public async ValueTask InitializeAsync() => _sqlContainer = await SqlServerContainers.StartAsync();

    public async ValueTask DisposeAsync()
    {
        if (_sqlContainer is not null)
            await _sqlContainer.DisposeAsync();
    }

    [Fact]
    public async Task MigrateAsync_ShouldCreateTheTablesOfEachServiceInItsOwnDatabase()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration["ConnectionStrings:sql"] = _sqlContainer.GetConnectionString();
        builder.Configuration["ConnectionStrings:rabbitmq"] = "amqp://localhost";
        builder.AddSetup();
        using var host = builder.Build();
        var serviceMigrations = host.Services.GetServices<IServiceMigration>().ToList();

        foreach (var serviceMigration in serviceMigrations)
        {
            await serviceMigration.MigrateAsync(TestContext.Current.CancellationToken);
        }

        serviceMigrations.Select(serviceMigration => serviceMigration.Service).ShouldBe(["accounts", "files", "fleet", "rides"]);
        (await CountAsync("accounts-db", "Accounts")).ShouldBe(1);
        (await CountAsync("files-db", "Files")).ShouldBe(1);
        (await CountAsync("fleet-db", "Vehicles")).ShouldBe(1);
        (await CountAsync("rides-db", "Rides")).ShouldBe(1);
    }

    private async Task<int> CountAsync(
        string database,
        string table)
    {
        var connectionString = new SqlConnectionStringBuilder(_sqlContainer.GetConnectionString()) { InitialCatalog = database };
        await using var connection = new SqlConnection(connectionString.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sys.tables WHERE name = @table AND SCHEMA_NAME(schema_id) = 'domain'";
        command.Parameters.AddWithValue("@table", table);
        return (int)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }
}
