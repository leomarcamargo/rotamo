using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Infrastructure.Data.Contexts;
using Rotamo.Security.TestSupport.Extensions;
using Testcontainers.MsSql;

namespace Rotamo.Accounts.IntegrationTests.Fixtures;

/// <summary>Hosts the Accounts API against SQL Server and Azurite containers. Requires Docker.</summary>
public sealed class AccountsApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // The account name and key of the Azurite emulator are public and the same on every machine.
    private const string AzuriteAccountKey = "Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==";
    private const int AzuriteBlobPort = 10000;

    private readonly MsSqlContainer _sqlContainer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-CU9-ubuntu-24.04").Build();

    private readonly IContainer _azuriteContainer = new ContainerBuilder("mcr.microsoft.com/azure-storage/azurite:3.37.0")
        .WithCommand("azurite-blob", "--blobHost", "0.0.0.0", "--skipApiVersionCheck", "--disableProductStyleUrl")
        .WithPortBinding(AzuriteBlobPort, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(AzuriteBlobPort))
        .Build();

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(_sqlContainer.StartAsync(), _azuriteContainer.StartAsync());

        // The API never migrates (Rotamo.Setup does), so the test applies the migrations itself.
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AccountsDbContext>().Database.MigrateAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _sqlContainer.DisposeAsync();
        await _azuriteContainer.DisposeAsync();
    }

    /// <summary>Reads an account straight from the database.</summary>
    /// <param name="accountId">The account identifier.</param>
    /// <returns>The account, or <see langword="null"/> when it does not exist.</returns>
    public async Task<Account?> ReadAccountAsync(Guid accountId)
    {
        await using var scope = Services.CreateAsyncScope();
        var accountsDbContext = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        return await accountsDbContext.Accounts.AsNoTracking().FirstOrDefaultAsync(account => account.Id == accountId);
    }

    /// <summary>Reads the payment methods of an account straight from the database, oldest first.</summary>
    /// <param name="accountId">The account.</param>
    /// <returns>The payment methods, none when the account has none.</returns>
    public async Task<IReadOnlyList<PaymentMethod>> ReadPaymentMethodsAsync(Guid accountId)
    {
        await using var scope = Services.CreateAsyncScope();
        var accountsDbContext = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        return await accountsDbContext.PaymentMethods
            .AsNoTracking()
            .Where(paymentMethod => paymentMethod.AccountId == accountId)
            .OrderBy(paymentMethod => paymentMethod.AddedAt)
            .ToListAsync();
    }

    /// <summary>Reads the status history of an account straight from the database, oldest first.</summary>
    /// <param name="accountId">The account.</param>
    /// <returns>The entries, none when the account has none.</returns>
    public async Task<IReadOnlyList<AccountStatusChange>> ReadStatusChangesAsync(Guid accountId)
    {
        await using var scope = Services.CreateAsyncScope();
        var accountsDbContext = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        return await accountsDbContext.AccountStatusChanges
            .AsNoTracking()
            .Where(statusChange => statusChange.AccountId == accountId)
            .OrderBy(statusChange => statusChange.OccurredAt)
            .ToListAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connectionString = new SqlConnectionStringBuilder(_sqlContainer.GetConnectionString()) { InitialCatalog = "accounts-db" };
        var blobEndpoint = $"http://{_azuriteContainer.Hostname}:{_azuriteContainer.GetMappedPublicPort(AzuriteBlobPort)}/devstoreaccount1";

        builder.UseSetting("ConnectionStrings:accounts-db", connectionString.ConnectionString);
        builder.UseSetting(
            "ConnectionStrings:blobs",
            $"DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey={AzuriteAccountKey};BlobEndpoint={blobEndpoint};");

        // The orphan cleanup deletes a blob as soon as no account points at it, so a test does not wait an hour.
        builder.UseSetting("Photos:OrphanGracePeriod", "00:00:01");
        builder.UseTestAuthentication();
    }
}
