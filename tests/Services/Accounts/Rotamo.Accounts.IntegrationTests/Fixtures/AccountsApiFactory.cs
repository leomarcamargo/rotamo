using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Infrastructure.Data.Contexts;
using Rotamo.Accounts.IntegrationTests.Fakes;
using Rotamo.Infrastructure.CrossCutting.Security.Abstractions;
using Rotamo.Security.TestSupport.Extensions;
using Rotamo.Testing.Containers;
using Testcontainers.MsSql;

namespace Rotamo.Accounts.IntegrationTests.Fixtures;

/// <summary>Hosts the Accounts API against a SQL Server container, with the Files service faked. Requires Docker.</summary>
public sealed class AccountsApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private MsSqlContainer _sqlContainer = null!;

    /// <summary>Stands in for the Files service behind the real client of Accounts.</summary>
    public FakeFilesHandler FilesHandler { get; } = new();

    /// <summary>Stands in for Keycloak: the token Accounts sends to Files, and the scopes it asked for.</summary>
    public FakeClientCredentialsTokenProvider TokenProvider { get; } = new();

    public async ValueTask InitializeAsync()
    {
        _sqlContainer = await SqlServerContainers.StartAsync();

        // The API never migrates (Rotamo.Setup does), so the test applies the migrations itself.
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AccountsDbContext>().Database.MigrateAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (_sqlContainer is not null)
            await _sqlContainer.DisposeAsync();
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

    /// <summary>Reads the files that wait to be deleted in Files, straight from the database.</summary>
    /// <returns>The queued files, none when the queue is empty.</returns>
    public async Task<IReadOnlyList<FileDeletion>> ReadFileDeletionsAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var accountsDbContext = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        return await accountsDbContext.FileDeletions.AsNoTracking().ToListAsync();
    }

    /// <summary>Reads the documents of an account straight from the database, oldest first.</summary>
    /// <param name="accountId">The account.</param>
    /// <returns>The documents, none when the account has none.</returns>
    public async Task<IReadOnlyList<Document>> ReadDocumentsAsync(Guid accountId)
    {
        await using var scope = Services.CreateAsyncScope();
        var accountsDbContext = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        return await accountsDbContext.Documents
            .AsNoTracking()
            .Include(document => document.Parameters)
            .Where(document => document.AccountId == accountId)
            .OrderBy(document => document.SubmittedAt)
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

        builder.UseSetting("ConnectionStrings:accounts-db", connectionString.ConnectionString);

        // The token endpoint is never called: the fake provider answers in place of Keycloak.
        builder.UseSetting("Keycloak:TokenEndpoint", "http://keycloak.test/token");
        builder.UseSetting("Keycloak:ClientId", "rotamo-accounts");
        builder.UseSetting("Keycloak:ClientSecret", "test-secret");
        builder.UseTestAuthentication();
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IClientCredentialsTokenProvider>(TokenProvider);
            services.ConfigureHttpClientDefaults(http => http.ConfigurePrimaryHttpMessageHandler(() => FilesHandler));
        });
    }
}
