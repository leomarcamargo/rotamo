using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rotamo.Files.Domain.Abstractions;
using Rotamo.Files.Infrastructure.Data.Contexts;
using Rotamo.Files.Infrastructure.Data.Repositories;
using Rotamo.Infrastructure.Persistence.Extensions;

namespace Rotamo.Files.Infrastructure.Data.Extensions;

/// <summary>Registration of the Files persistence.</summary>
public static class FilesDataExtensions
{
    /// <summary>The connection string name of the Files database.</summary>
    public const string ConnectionStringName = "files-db";

    /// <summary>Adds the database context and the repository.</summary>
    /// <param name="builder">The application builder.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IHostApplicationBuilder AddFilesData(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddServiceDbContext<FilesDbContext>(ConnectionStringName);
        builder.Services.AddScoped<IStoredFileRepository, StoredFileRepository>();

        return builder;
    }
}
