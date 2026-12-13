using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Infrastructure.Persistence.Configurations;

namespace Rotamo.Accounts.Infrastructure.Data.Configurations;

/// <summary>The mapping of <see cref="PaymentMethod"/>.</summary>
internal sealed class PaymentMethodConfiguration : EntityConfiguration<PaymentMethod>
{
    /// <summary>The name of the unique index of the token inside an account.</summary>
    public const string TokenIndexName = "UX_PaymentMethods_AccountId_Token";

    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<PaymentMethod> builder)
    {
        builder.ToTable("PaymentMethods");
        builder.HasKey(paymentMethod => paymentMethod.Id);

        builder.Property(paymentMethod => paymentMethod.Id).ValueGeneratedNever();
        builder.Property(paymentMethod => paymentMethod.Token).IsRequired().HasMaxLength(100);
        builder.Property(paymentMethod => paymentMethod.Brand).IsRequired().HasMaxLength(30);
        builder.Property(paymentMethod => paymentMethod.LastFour).IsRequired().HasMaxLength(4);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(paymentMethod => paymentMethod.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(paymentMethod => new { paymentMethod.AccountId, paymentMethod.AddedAt });

        // The same token cannot be added twice to an account, so a retried request does not copy the card.
        builder.HasIndex(paymentMethod => new { paymentMethod.AccountId, paymentMethod.Token })
            .IsUnique()
            .HasDatabaseName(TokenIndexName);

        // The database guarantees at most one default per account, even when two requests race.
        builder.HasIndex(paymentMethod => paymentMethod.AccountId)
            .IsUnique()
            .HasFilter($"[{nameof(PaymentMethod.IsDefault)}] = 1")
            .HasDatabaseName("UX_PaymentMethods_AccountId_Default");
    }
}
