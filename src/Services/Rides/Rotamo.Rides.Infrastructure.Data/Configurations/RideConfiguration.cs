using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rotamo.Infrastructure.Persistence.Configurations;
using Rotamo.Rides.Domain.Entities;

namespace Rotamo.Rides.Infrastructure.Data.Configurations;

/// <summary>Maps <see cref="Ride"/>.</summary>
internal sealed class RideConfiguration : EntityConfiguration<Ride>
{
    /// <summary>The name of the index that allows one active ride per vehicle.</summary>
    public const string ActiveVehicleIndexName = "IX_Rides_VehicleId_Active";

    /// <summary>The name of the index that allows one active ride per account.</summary>
    public const string ActiveAccountIndexName = "IX_Rides_AccountId_Active";

    // The rides that hold their vehicle and their account. The database is the final guarantee of the rule.
    private const string ActiveFilter = "[Status] IN ('Pending', 'InProgress')";

    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<Ride> builder)
    {
        builder.ToTable("Rides");
        builder.HasKey(ride => ride.Id);
        builder.Property(ride => ride.Id).ValueGeneratedNever();
        builder.Property(ride => ride.VehicleId).IsRequired();
        builder.Property(ride => ride.AccountId).IsRequired();
        builder.Property(ride => ride.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(ride => ride.StartedAt);
        builder.Property(ride => ride.FinishedAt);
        builder.Property(ride => ride.OdometerKm).HasPrecision(12, 3);
        builder.Property(ride => ride.EnergyPercent);
        builder.Property(ride => ride.FailureReason).HasMaxLength(500);
        builder.Property(ride => ride.Version).IsRequired();

        builder.HasIndex(ride => ride.VehicleId, ActiveVehicleIndexName)
            .IsUnique()
            .HasFilter(ActiveFilter);
        builder.HasIndex(ride => ride.AccountId, ActiveAccountIndexName)
            .IsUnique()
            .HasFilter(ActiveFilter);
        builder.HasIndex(ride => ride.VehicleId);
    }
}
