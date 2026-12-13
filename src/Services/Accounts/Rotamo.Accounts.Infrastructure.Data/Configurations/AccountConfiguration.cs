using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Infrastructure.Persistence.Configurations;

namespace Rotamo.Accounts.Infrastructure.Data.Configurations;

/// <summary>The mapping of <see cref="Account"/>.</summary>
internal sealed class AccountConfiguration : EntityConfiguration<Account>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Accounts");
        builder.HasKey(account => account.Id);

        // The identifier is the subject of the token, so the database never generates it.
        builder.Property(account => account.Id).ValueGeneratedNever();
        builder.Property(account => account.Name).IsRequired().HasMaxLength(200);
        builder.Property(account => account.Email).IsRequired().HasMaxLength(320);
        builder.Property(account => account.PhoneNumber).HasMaxLength(30);
        builder.Property(account => account.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(account => account.BlockReason).HasMaxLength(500);
        builder.Property(account => account.PhotoExtension).HasMaxLength(10);

        builder.OwnsOne(account => account.DriverLicense, license =>
        {
            license.Property(driverLicense => driverLicense.Number).HasMaxLength(11);
            license.Property(driverLicense => driverLicense.Category).HasMaxLength(2);
        });

        builder.OwnsOne(account => account.PaymentMethod, paymentMethod =>
        {
            paymentMethod.Property(method => method.Token).HasMaxLength(100);
            paymentMethod.Property(method => method.Brand).HasMaxLength(30);
            paymentMethod.Property(method => method.LastFour).HasMaxLength(4);
        });

        builder.HasIndex(account => account.Email).IsUnique();
        builder.HasIndex(account => new { account.Status, account.CreatedAt });
    }
}
