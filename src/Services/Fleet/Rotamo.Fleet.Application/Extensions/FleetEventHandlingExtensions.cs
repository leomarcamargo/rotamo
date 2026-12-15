using Microsoft.Extensions.DependencyInjection;
using Rotamo.Fleet.Application.Options;
using Rotamo.Fleet.Application.Services;
using Rotamo.Fleet.Application.Services.Abstractions;

namespace Rotamo.Fleet.Application.Extensions;

/// <summary>
/// Registration of what the worker of Fleet needs to handle the events of Rides. The API does not call it: it needs
/// neither the inbox nor the outbox.
/// </summary>
public static class FleetEventHandlingExtensions
{
    /// <summary>
    /// Adds the service that unlocks and releases the vehicle of a ride, and the simulated telematics it uses until v0.5
    /// replaces it with the real adapters. Bind <see cref="FakeTelematicsOptions"/> to choose the plates that refuse to unlock.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddFleetEventHandling(this IServiceCollection services)
    {
        services.AddSingleton<IVehicleLocker, FakeVehicleLocker>();
        services.AddScoped<IRideVehicleService, RideVehicleService>();

        return services;
    }
}
