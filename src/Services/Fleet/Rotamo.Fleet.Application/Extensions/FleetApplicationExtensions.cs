using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Application.Core.Behaviors;
using Rotamo.Fleet.Application.Services;
using Rotamo.Fleet.Application.Services.Abstractions;

namespace Rotamo.Fleet.Application.Extensions;

/// <summary>Registration of the Fleet use cases.</summary>
public static class FleetApplicationExtensions
{
    /// <summary>Adds the mediator, its handlers, the validation step and the validators.</summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddFleetApplication(this IServiceCollection services)
    {
        services.AddMediator(options =>
        {
            // Scoped, because the handlers depend on the scoped DbContext. The library default is Singleton.
            options.ServiceLifetime = ServiceLifetime.Scoped;
            options.PipelineBehaviors = [typeof(ValidationBehavior<,>)];
        });
        services.AddValidatorsFromAssemblyContaining(typeof(FleetApplicationExtensions));
        services.AddScoped<IVehicleFileService, VehicleFileService>();

        // The telematics provider is simulated until v0.5 replaces it with the real adapters.
        services.AddSingleton<IVehicleLocker, FakeVehicleLocker>();

        return services;
    }
}
