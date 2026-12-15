using Microsoft.Extensions.DependencyInjection;
using Rotamo.Rides.Application.Services;
using Rotamo.Rides.Application.Services.Abstractions;

namespace Rotamo.Rides.Application.Extensions;

/// <summary>
/// Registration of what the worker of Rides needs to handle the events of Fleet. The API does not call it: it needs
/// neither the pending-ride service nor the options of its timeout.
/// </summary>
public static class RidesEventHandlingExtensions
{
    /// <summary>Adds the service that starts and fails the pending rides.</summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddRidesEventHandling(this IServiceCollection services)
    {
        services.AddScoped<IPendingRideService, PendingRideService>();

        return services;
    }
}
