using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Accounts.Application.Options;
using Rotamo.Accounts.Application.Services;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Application.Core.Behaviors;

namespace Rotamo.Accounts.Application.Extensions;

/// <summary>Registration of the Accounts use cases.</summary>
public static class AccountsApplicationExtensions
{
    /// <summary>Adds the mediator, its handlers, the validation step, the validators and the file service.</summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddAccountsApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddMediator(options =>
        {
            // Scoped, because the handlers depend on the scoped DbContext. The library default is Singleton.
            options.ServiceLifetime = ServiceLifetime.Scoped;
            options.PipelineBehaviors = [typeof(ValidationBehavior<,>)];
        });
        services.AddValidatorsFromAssemblyContaining(typeof(AccountsApplicationExtensions));
        services.AddOptions<FileDeletionOptions>()
            .BindConfiguration(FileDeletionOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddScoped<IAccountFileService, AccountFileService>();
        services.AddScoped<IFileDeletionService, FileDeletionService>();

        return services;
    }
}
