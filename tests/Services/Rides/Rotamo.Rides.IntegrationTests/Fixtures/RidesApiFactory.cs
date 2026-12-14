using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Infrastructure.CrossCutting.Security.Abstractions;
using Rotamo.Rides.Infrastructure.Data.Contexts;
using Rotamo.Rides.IntegrationTests.Fakes;
using Rotamo.Security.TestSupport.Extensions;
using Rotamo.Testing.Containers;
using Testcontainers.MsSql;
using Testcontainers.Redis;

namespace Rotamo.Rides.IntegrationTests.Fixtures;

/// <summary>Hosts the Rides API against SQL Server and Redis containers, with a fake Fleet and a fake Accounts. Requires Docker.</summary>
public sealed class RidesApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private MsSqlContainer _sqlContainer = null!;
    private readonly RedisContainer _redisContainer = new RedisBuilder("redis:8.12.2").Build();

    public FakeFleetHandler FleetHandler { get; } = new();

    public FakeAccountsHandler AccountsHandler { get; } = new();

    /// <summary>Stands in for Keycloak: the token Rides sends to Fleet, and the scopes it asked for.</summary>
    public FakeClientCredentialsTokenProvider TokenProvider { get; } = new();

    public async ValueTask InitializeAsync()
    {
        // Both start together. SQL Server is started again if it exits during its start, and its container is kept even
        // when Redis fails, so DisposeAsync removes it.
        var redisStart = _redisContainer.StartAsync();
        var sqlStart = SqlServerContainers.StartAsync();

        try
        {
            await Task.WhenAll(redisStart, sqlStart);
        }
        finally
        {
            if (sqlStart.IsCompletedSuccessfully)
                _sqlContainer = sqlStart.Result;
        }

        // The API never migrates (Rotamo.Setup does), so the test applies the migrations itself.
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<RidesDbContext>().Database.MigrateAsync();
    }

    /// <summary>Stops the Redis container, as an outage would. It is not started again.</summary>
    /// <returns>A task that completes when Redis is down.</returns>
    public Task StopRedisAsync() => _redisContainer.StopAsync();

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (_sqlContainer is not null)
            await _sqlContainer.DisposeAsync();

        await _redisContainer.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connectionString = new SqlConnectionStringBuilder(_sqlContainer.GetConnectionString()) { InitialCatalog = "rides-db" };
        builder.UseSetting("ConnectionStrings:rides-db", connectionString.ConnectionString);
        builder.UseSetting("ConnectionStrings:redis", _redisContainer.GetConnectionString());
        builder.UseTestAuthentication();

        // The token endpoint is never called: the fake provider answers in place of Keycloak.
        builder.UseSetting("Keycloak:TokenEndpoint", "http://keycloak.test/token");
        builder.UseSetting("Keycloak:ClientId", "rotamo-rides");
        builder.UseSetting("Keycloak:ClientSecret", "test-secret");
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IClientCredentialsTokenProvider>(TokenProvider);
            services.ConfigureHttpClientDefaults(http => http.ConfigurePrimaryHttpMessageHandler(
                () => new FakeServicesHandler(FleetHandler, AccountsHandler)));
        });
    }
}
