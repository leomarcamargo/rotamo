using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rotamo.Fleet.Domain.Entities;
using Rotamo.Infrastructure.Persistence.Configurations;

namespace Rotamo.Fleet.Infrastructure.Data.Configurations;

/// <summary>Maps <see cref="Reservation"/>. The key on the ride is what makes reserving idempotent.</summary>
internal sealed class ReservationConfiguration : EntityConfiguration<Reservation>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("Reservations");
        builder.HasKey(reservation => reservation.RideId);
        builder.Property(reservation => reservation.RideId).ValueGeneratedNever();
        builder.Property(reservation => reservation.ExpiresAt).IsRequired();
        builder.Property(reservation => reservation.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(reservation => reservation.RideVersion).IsRequired();
        builder.HasOne<Vehicle>()
            .WithMany()
            .HasForeignKey(reservation => reservation.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
