using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Rotamo.Accounts.Infrastructure.Data.Contexts;
using Rotamo.Contracts.Topologies;
using Rotamo.Files.Infrastructure.Data.Contexts;
using Rotamo.Fleet.Infrastructure.Data.Contexts;
using Rotamo.Rides.Infrastructure.Data.Contexts;
using Rotamo.Setup.Abstractions;
using Rotamo.Setup.Brokers;
using Rotamo.Setup.Catalogs;
using Rotamo.Setup.Databases;
using Rotamo.Setup.Migrations;
using Rotamo.Setup.Options;
using Rotamo.Setup.Runners;

namespace Rotamo.Setup.Extensions;

/// <summary>Registers the setup options, steps and runner.</summary>
internal static class SetupServiceCollectionExtensions
{
    /// <summary>Adds everything the one-shot setup run needs.</summary>
    /// <param name="builder">The application builder.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IHostApplicationBuilder AddSetup(this IHostApplicationBuilder builder)
    {
        builder.Services
            .AddOptions<SetupOptions>()
            .BindConfiguration(SetupOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        builder.Services.AddSingleton(RotamoTopology.Create());

        // Aspire injects ConnectionStrings:sql and ConnectionStrings:rabbitmq through WithReference.
        var sqlConnectionString = builder.Configuration.GetConnectionString("sql")
            ?? throw new InvalidOperationException("The 'sql' connection string is not configured.");
        var rabbitMqConnectionString = builder.Configuration.GetConnectionString("rabbitmq")
            ?? throw new InvalidOperationException("The 'rabbitmq' connection string is not configured.");

        builder.Services.AddServiceMigration<AccountsDbContext>("accounts", sqlConnectionString, options => new AccountsDbContext(options));
        builder.Services.AddServiceMigration<FilesDbContext>("files", sqlConnectionString, options => new FilesDbContext(options));
        builder.Services.AddServiceMigration<FleetDbContext>("fleet", sqlConnectionString, options => new FleetDbContext(options));
        builder.Services.AddServiceMigration<RidesDbContext>("rides", sqlConnectionString, options => new RidesDbContext(options));

        // The order matters: databases and logins first, then the migrations that need them, then the broker topology.
        builder.Services.AddSingleton<ISetupStep>(provider => new DatabaseProvisioningStep(
            sqlConnectionString,
            provider.GetRequiredService<IOptions<SetupOptions>>(),
            provider.GetRequiredService<ILogger<DatabaseProvisioningStep>>()));
        builder.Services.AddSingleton<ISetupStep, MigrationStep>();
        builder.Services.AddSingleton<ISetupStep>(provider => new BrokerTopologyStep(
            provider.GetRequiredService<TopologyCatalog>(),
            cancellationToken => OpenBrokerSessionAsync(rabbitMqConnectionString, cancellationToken),
            provider.GetRequiredService<ILogger<BrokerTopologyStep>>()));

        builder.Services.AddHostedService<SetupRunner>();

        return builder;
    }

    private static void AddServiceMigration<TContext>(
        this IServiceCollection services,
        string service,
        string sqlConnectionString,
        Func<DbContextOptions<TContext>, TContext> createDbContext)
        where TContext : DbContext
    {
        var connectionString = new SqlConnectionStringBuilder(sqlConnectionString)
        {
            InitialCatalog = ServiceCatalog.DatabaseOf(service),
        }.ConnectionString;

        services.AddSingleton<IServiceMigration>(new DbContextServiceMigration<TContext>(
            service,
            () => createDbContext(new DbContextOptionsBuilder<TContext>().UseSqlServer(connectionString).Options)));
    }

    private static async Task<BrokerSession> OpenBrokerSessionAsync(
        string connectionString,
        CancellationToken cancellationToken)
    {
        var connectionFactory = new ConnectionFactory { Uri = new Uri(connectionString) };
        var connection = await connectionFactory.CreateConnectionAsync(cancellationToken);
        var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        return new BrokerSession(new RabbitMqBrokerAdmin(channel), new RabbitMqConnectionHandle(channel, connection));
    }
}
