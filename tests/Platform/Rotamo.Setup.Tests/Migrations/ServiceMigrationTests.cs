using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rotamo.Setup.Abstractions;
using Rotamo.Setup.Extensions;
using Rotamo.Setup.Tests.Fixtures;
using Shouldly;

namespace Rotamo.Setup.Tests.Migrations;

/// <summary>Runs the registered service migrations against a real SQL Server container. Requires Docker.</summary>
public sealed class ServiceMigrationTests(SqlServerFixture sqlServerFixture) : IClassFixture<SqlServerFixture>
{
    [Fact]
    public async Task MigrateAsync_ShouldCreateTheTablesOfEachServiceInItsOwnDatabase()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration["ConnectionStrings:sql"] = sqlServerFixture.ConnectionString;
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
        var connectionString = new SqlConnectionStringBuilder(sqlServerFixture.ConnectionString) { InitialCatalog = database };
        await using var connection = new SqlConnection(connectionString.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sys.tables WHERE name = @table AND SCHEMA_NAME(schema_id) = 'domain'";
        command.Parameters.AddWithValue("@table", table);
        return (int)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }
}
