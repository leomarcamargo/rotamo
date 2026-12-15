using Microsoft.EntityFrameworkCore;
using Rotamo.Infrastructure.CrossCutting.Messaging.Extensions;
using Rotamo.Rides.Domain.Entities;
using Rotamo.Rides.Infrastructure.Data.Configurations;

namespace Rotamo.Rides.Infrastructure.Data.Contexts;

/// <summary>The database of the Rides service.</summary>
/// <param name="options">The context options.</param>
public sealed class RidesDbContext(DbContextOptions<RidesDbContext> options) : DbContext(options)
{
    /// <summary>The rides.</summary>
    public DbSet<Ride> Rides => Set<Ride>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.HasDefaultSchema("domain");
        modelBuilder.ApplyConfiguration(new RideConfiguration());
        modelBuilder.ApplyMessaging();
    }
}
