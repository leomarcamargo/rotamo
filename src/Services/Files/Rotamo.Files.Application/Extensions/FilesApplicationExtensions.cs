using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Rotamo.Application.Core.Behaviors;
using Rotamo.Files.Application.Options;
using Rotamo.Files.Application.Services;
using Rotamo.Files.Application.Services.Abstractions;

namespace Rotamo.Files.Application.Extensions;

/// <summary>Registration of the Files use cases.</summary>
public static class FilesApplicationExtensions
{
    /// <summary>Adds the mediator, its handlers, the validation step, the validators, the settings and the services.</summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddFilesApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddMediator(options =>
        {
            // Scoped, because the handlers depend on the scoped DbContext. The library default is Singleton.
            options.ServiceLifetime = ServiceLifetime.Scoped;
            options.PipelineBehaviors = [typeof(ValidationBehavior<,>)];
        });
        services.AddValidatorsFromAssemblyContaining(typeof(FilesApplicationExtensions));
        services.AddOptions<FilesOptions>()
            .BindConfiguration(FilesOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<FilesOptions>, FilesOptionsValidator>();
        services.AddSingleton<IFolderPolicyService, FolderPolicyService>();
        services.AddScoped<IFileBlobService, FileBlobService>();
        services.AddScoped<IFileCleaner, FileCleaner>();

        return services;
    }
}
