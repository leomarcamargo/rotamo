using Microsoft.EntityFrameworkCore;
using Rotamo.Files.Domain.Entities;
using Rotamo.Files.Infrastructure.Data.Configurations;

namespace Rotamo.Files.Infrastructure.Data.Contexts;

/// <summary>The database of the Files service.</summary>
/// <param name="options">The context options.</param>
public sealed class FilesDbContext(DbContextOptions<FilesDbContext> options) : DbContext(options)
{
    /// <summary>The records of the stored files.</summary>
    public DbSet<StoredFile> Files => Set<StoredFile>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.HasDefaultSchema("domain");
        modelBuilder.ApplyConfiguration(new StoredFileConfiguration());
    }
}
