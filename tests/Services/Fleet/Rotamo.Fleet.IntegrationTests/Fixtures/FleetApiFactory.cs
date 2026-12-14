using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Rotamo.Fleet.Infrastructure.Data.Contexts;
using Rotamo.Fleet.IntegrationTests.Fakes;
using Rotamo.Infrastructure.CrossCutting.Security.Abstractions;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Extensions;
using Rotamo.Security.TestSupport.Tokens;
using Rotamo.Testing.Containers;
using Testcontainers.MsSql;

namespace Rotamo.Fleet.IntegrationTests.Fixtures;

/// <summary>Hosts the Fleet API against a SQL Server container. Requires Docker.</summary>
public sealed class FleetApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private MsSqlContainer _sqlContainer = null!;

    /// <summary>The clock of the API. It only moves when a test advances it, and so does the expiry job.</summary>
    public FakeTimeProvider TimeProvider { get; } = new(System.TimeProvider.System.GetUtcNow());

    /// <summary>Stands in for the Files service behind the real client of Fleet.</summary>
    public FakeFilesHandler FilesHandler { get; } = new();

    /// <summary>Creates a client signed in as a fleet operator.</summary>
    /// <returns>The client.</returns>
    public HttpClient CreateOperatorClient() =>
        CreateClientWithToken(TestTokenIssuer.ForUser(Guid.CreateVersion7(), Audiences.FleetApi, Roles.FleetOperator));

    /// <summary>Creates a client with the token of the Rides service, which reserves vehicles and reads telemetry.</summary>
    /// <returns>The client.</returns>
    public HttpClient CreateRidesClient() =>
        CreateClientWithToken(TestTokenIssuer.ForService(
            ClientIds.Rides,
            Audiences.FleetApi,
            Scopes.FleetReservationsWrite,
            Scopes.FleetTelemetryRead));

    /// <summary>Creates a client that sends the token as its bearer credential.</summary>
    /// <param name="token">The access token.</param>
    /// <returns>The client.</returns>
    public HttpClient CreateClientWithToken(string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public async ValueTask InitializeAsync()
    {
        _sqlContainer = await SqlServerContainers.StartAsync();

        // The API never migrates (Rotamo.Setup does), so the test applies the migrations itself.
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<FleetDbContext>().Database.MigrateAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (_sqlContainer is not null)
            await _sqlContainer.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connectionString = new SqlConnectionStringBuilder(_sqlContainer.GetConnectionString()) { InitialCatalog = "fleet-db" };
        builder.UseSetting("ConnectionStrings:fleet-db", connectionString.ConnectionString);

        // The token endpoint is never called: the fake provider answers in place of Keycloak.
        builder.UseSetting("Keycloak:TokenEndpoint", "http://keycloak.test/token");
        builder.UseSetting("Keycloak:ClientId", "rotamo-fleet");
        builder.UseSetting("Keycloak:ClientSecret", "test-secret");
        builder.UseTestAuthentication();
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(TimeProvider);
            services.AddSingleton<IClientCredentialsTokenProvider>(new FakeClientCredentialsTokenProvider());
            services.ConfigureHttpClientDefaults(http => http.ConfigurePrimaryHttpMessageHandler(() => FilesHandler));
        });
    }
}
