using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Rotamo.Setup.Catalogs;
using Rotamo.Setup.Databases;
using Rotamo.Setup.Options;
using Rotamo.Testing.Containers;
using Shouldly;
using Testcontainers.MsSql;

namespace Rotamo.Setup.Tests.Databases;

/// <summary>Runs the step against a real SQL Server container. Requires Docker.</summary>
public sealed class DatabaseProvisioningStepTests : IAsyncLifetime
{
    private MsSqlContainer _sqlContainer = null!;

    public async ValueTask InitializeAsync() => _sqlContainer = await SqlServerContainers.StartAsync();

    public async ValueTask DisposeAsync()
    {
        if (_sqlContainer is not null)
            await _sqlContainer.DisposeAsync();
    }

    [Fact]
    public async Task RunAsync_ShouldCreateADatabaseAndARestrictedLoginPerService()
    {
        await CreateStep().RunAsync(TestContext.Current.CancellationToken);

        foreach (var service in ServiceCatalog.Services)
        {
            await using var connection = new SqlConnection(LoginConnectionString(service));
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            (await ScalarAsync(connection, "SELECT DB_NAME()")).ShouldBe(ServiceCatalog.DatabaseOf(service));
        }

        // The fleet login has no user in the rides database, so it cannot read it.
        await using var fleetConnection = new SqlConnection(LoginConnectionString("fleet"));
        await fleetConnection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = fleetConnection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM [rides-db].sys.tables";
        await Should.ThrowAsync<SqlException>(() => command.ExecuteScalarAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RunAsync_WhenRunAgainWithAChangedPassword_ShouldApplyIt()
    {
        await CreateStep().RunAsync(TestContext.Current.CancellationToken);
        await CreateStep(passwordSuffix: "-changed").RunAsync(TestContext.Current.CancellationToken);

        await using var connection = new SqlConnection(LoginConnectionString("fleet", passwordSuffix: "-changed"));
        await Should.NotThrowAsync(() => connection.OpenAsync(TestContext.Current.CancellationToken));
    }

    private static string PasswordOf(
        string service,
        string suffix) => $"P@ssw0rd-{service}'{suffix}";

    private DatabaseProvisioningStep CreateStep(string passwordSuffix = "")
    {
        var setupOptions = new SetupOptions();
        foreach (var service in ServiceCatalog.Services)
        {
            setupOptions.Logins[service] = new LoginOptions { Password = PasswordOf(service, passwordSuffix) };
        }

        return new DatabaseProvisioningStep(
            _sqlContainer.GetConnectionString(),
            Microsoft.Extensions.Options.Options.Create(setupOptions),
            NullLogger<DatabaseProvisioningStep>.Instance);
    }

    private string LoginConnectionString(
        string service,
        string passwordSuffix = "")
    {
        var builder = new SqlConnectionStringBuilder(_sqlContainer.GetConnectionString())
        {
            UserID = service,
            Password = PasswordOf(service, passwordSuffix),
            InitialCatalog = ServiceCatalog.DatabaseOf(service),
        };
        return builder.ConnectionString;
    }

    private static async Task<string?> ScalarAsync(
        SqlConnection connection,
        string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return (await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))?.ToString();
    }
}
