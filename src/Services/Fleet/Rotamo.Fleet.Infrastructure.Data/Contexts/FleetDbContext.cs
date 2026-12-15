using Microsoft.EntityFrameworkCore;
using Rotamo.Fleet.Domain.Entities;
using Rotamo.Fleet.Infrastructure.Data.Configurations;
using Rotamo.Infrastructure.CrossCutting.Messaging.Extensions;

namespace Rotamo.Fleet.Infrastructure.Data.Contexts;

/// <summary>The database of the Fleet service.</summary>
/// <param name="options">The context options.</param>
public sealed class FleetDbContext(DbContextOptions<FleetDbContext> options) : DbContext(options)
{
    /// <summary>The vehicles.</summary>
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();

    /// <summary>The reservations.</summary>
    public DbSet<Reservation> Reservations => Set<Reservation>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.HasDefaultSchema("domain");
        modelBuilder.ApplyConfiguration(new VehicleConfiguration());
        modelBuilder.ApplyConfiguration(new ReservationConfiguration());
        modelBuilder.ApplyMessaging();
    }
}
