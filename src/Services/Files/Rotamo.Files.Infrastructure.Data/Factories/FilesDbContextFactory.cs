using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Rotamo.Files.Infrastructure.Data.Contexts;

namespace Rotamo.Files.Infrastructure.Data.Factories;

/// <summary>Creates the context for the <c>dotnet ef</c> tools, so adding a migration needs no running service.</summary>
internal sealed class FilesDbContextFactory : IDesignTimeDbContextFactory<FilesDbContext>
{
    /// <inheritdoc />
    public FilesDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<FilesDbContext>()
            .UseSqlServer("Server=localhost,14333;Database=files-db;Integrated Security=true")
            .Options);
}
