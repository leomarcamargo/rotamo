using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Files.Domain.Entities;
using Rotamo.Files.Infrastructure.Data.Contexts;
using Rotamo.Infrastructure.Core.Storages;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Extensions;
using Rotamo.Testing.Containers;
using Testcontainers.MsSql;

namespace Rotamo.Files.IntegrationTests.Fixtures;

/// <summary>Hosts the Files API against SQL Server and Azurite containers. Requires Docker.</summary>
public sealed class FilesApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // The account name and key of the Azurite emulator are public and the same on every machine.
    private const string AzuriteAccountKey = "Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==";
    private const int AzuriteBlobPort = 10000;

    private MsSqlContainer _sqlContainer = null!;

    private readonly IContainer _azuriteContainer = new ContainerBuilder("mcr.microsoft.com/azure-storage/azurite:3.37.0")
        .WithCommand("azurite-blob", "--blobHost", "0.0.0.0", "--skipApiVersionCheck", "--disableProductStyleUrl")
        .WithPortBinding(AzuriteBlobPort, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(AzuriteBlobPort))
        .Build();

    public async ValueTask InitializeAsync()
    {
        // Both start together. SQL Server is started again if it exits during its start, and its container is kept even
        // when Azurite fails, so DisposeAsync removes it.
        var azuriteStart = _azuriteContainer.StartAsync();
        var sqlStart = SqlServerContainers.StartAsync();

        try
        {
            await Task.WhenAll(azuriteStart, sqlStart);
        }
        finally
        {
            if (sqlStart.IsCompletedSuccessfully)
                _sqlContainer = sqlStart.Result;
        }

        // The API never migrates (Rotamo.Setup does), so the test applies the migrations itself.
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<FilesDbContext>().Database.MigrateAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (_sqlContainer is not null)
            await _sqlContainer.DisposeAsync();

        await _azuriteContainer.DisposeAsync();
    }

    /// <summary>Reads a file record straight from the database.</summary>
    /// <param name="fileId">The file.</param>
    /// <returns>The record, or <see langword="null"/> when it does not exist.</returns>
    public async Task<StoredFile?> ReadFileAsync(Guid fileId)
    {
        await using var scope = Services.CreateAsyncScope();
        var filesDbContext = scope.ServiceProvider.GetRequiredService<FilesDbContext>();
        return await filesDbContext.Files.AsNoTracking().FirstOrDefaultAsync(storedFile => storedFile.Id == fileId);
    }

    /// <summary>Moves the end of the time to confirm a pending file into the past, as if it had been waiting for hours.</summary>
    /// <param name="fileId">The file.</param>
    /// <returns>A task that completes when the record is changed.</returns>
    public async Task ExpireAsync(Guid fileId)
    {
        await using var scope = Services.CreateAsyncScope();
        var filesDbContext = scope.ServiceProvider.GetRequiredService<FilesDbContext>();
        var past = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow().AddHours(-1);

        await filesDbContext.Files
            .Where(storedFile => storedFile.Id == fileId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(storedFile => storedFile.ExpiresAt, past));
    }

    /// <summary>Lists the blobs of a folder straight from the storage.</summary>
    /// <param name="folder">The folder, which is also the container.</param>
    /// <returns>The blob names.</returns>
    public async Task<IReadOnlyList<string>> ReadBlobNamesAsync(string folder)
    {
        await using var scope = Services.CreateAsyncScope();
        var storageProvider = scope.ServiceProvider.GetRequiredService<IStorageProvider>();
        var blobs = await storageProvider.ListAsync(folder);
        return [.. blobs.Select(blob => blob.Name)];
    }

    /// <summary>Stores a blob that no record points at, as a crash between the two writes would leave.</summary>
    /// <param name="folder">The folder, which is also the container.</param>
    /// <param name="blobName">The blob name.</param>
    /// <returns>A task that completes when the blob is stored.</returns>
    public async Task StoreOrphanBlobAsync(
        string folder,
        string blobName)
    {
        await using var scope = Services.CreateAsyncScope();
        var storageProvider = scope.ServiceProvider.GetRequiredService<IStorageProvider>();
        await using var content = new MemoryStream([0xFF, 0xD8, 0xFF, 0xE0]);
        await storageProvider.UploadAsync(folder, blobName, content, "image/jpeg");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connectionString = new SqlConnectionStringBuilder(_sqlContainer.GetConnectionString()) { InitialCatalog = "files-db" };
        var blobEndpoint = $"http://{_azuriteContainer.Hostname}:{_azuriteContainer.GetMappedPublicPort(AzuriteBlobPort)}/devstoreaccount1";

        builder.UseSetting("ConnectionStrings:files-db", connectionString.ConnectionString);
        builder.UseSetting(
            "ConnectionStrings:blobs",
            $"DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey={AzuriteAccountKey};BlobEndpoint={blobEndpoint};");

        // The cleanup deletes a blob without a record as soon as it is one second old, so a test does not wait an hour.
        builder.UseSetting("Files:OrphanGracePeriod", "00:00:01");

        // Only Fleet may write this folder, which lets a test show that Accounts is refused.
        builder.UseSetting("Files:Folders:vehicle-images:Formats:0", "jpeg");
        builder.UseSetting("Files:Folders:vehicle-images:MaxBytes", "1048576");
        builder.UseSetting("Files:Folders:vehicle-images:Writers:0", ClientIds.Fleet);
        builder.UseTestAuthentication();
    }
}
