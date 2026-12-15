using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rotamo.Fleet.Domain.Entities;
using Rotamo.Infrastructure.Persistence.Configurations;

namespace Rotamo.Fleet.Infrastructure.Data.Configurations;

/// <summary>Maps <see cref="Vehicle"/>.</summary>
internal sealed class VehicleConfiguration : EntityConfiguration<Vehicle>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<Vehicle> builder)
    {
        builder.ToTable("Vehicles");
        builder.HasKey(vehicle => vehicle.Id);
        builder.Property(vehicle => vehicle.Id).ValueGeneratedNever();
        builder.Property(vehicle => vehicle.Plate).IsRequired().HasMaxLength(15);
        builder.HasIndex(vehicle => vehicle.Plate).IsUnique();
        builder.Property(vehicle => vehicle.Model).IsRequired().HasMaxLength(100);
        builder.Property(vehicle => vehicle.Category).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(vehicle => vehicle.EnergyType).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(vehicle => vehicle.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(vehicle => vehicle.Version).IsRequired();
        builder.Property(vehicle => vehicle.RideId);
        builder.Property(vehicle => vehicle.ReservedUntil);
        builder.Property(vehicle => vehicle.PhotoFileId);

        // The expiry job looks for reserved vehicles past their deadline.
        builder.HasIndex(vehicle => new { vehicle.Status, vehicle.ReservedUntil });
    }
}
