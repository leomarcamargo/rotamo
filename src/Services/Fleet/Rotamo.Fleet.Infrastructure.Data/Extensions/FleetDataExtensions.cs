using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rotamo.Fleet.Domain.Abstractions;
using Rotamo.Fleet.Infrastructure.Data.Contexts;
using Rotamo.Fleet.Infrastructure.Data.Repositories;
using Rotamo.Infrastructure.Persistence.Extensions;

namespace Rotamo.Fleet.Infrastructure.Data.Extensions;

/// <summary>Registration of the Fleet persistence.</summary>
public static class FleetDataExtensions
{
    /// <summary>The connection string name of the Fleet database.</summary>
    public const string ConnectionStringName = "fleet-db";

    /// <summary>Adds the database context and the repositories.</summary>
    /// <param name="builder">The application builder.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IHostApplicationBuilder AddFleetData(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddServiceDbContext<FleetDbContext>(ConnectionStringName);
        builder.Services.AddScoped<IVehicleRepository, VehicleRepository>();
        builder.Services.AddScoped<IReservationRepository, ReservationRepository>();

        return builder;
    }
}
