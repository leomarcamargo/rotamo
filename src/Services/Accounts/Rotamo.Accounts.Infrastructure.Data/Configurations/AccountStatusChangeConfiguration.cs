using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Infrastructure.Persistence.Configurations;

namespace Rotamo.Accounts.Infrastructure.Data.Configurations;

/// <summary>The mapping of <see cref="AccountStatusChange"/>.</summary>
internal sealed class AccountStatusChangeConfiguration : EntityConfiguration<AccountStatusChange>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<AccountStatusChange> builder)
    {
        builder.ToTable("AccountStatusChanges");
        builder.HasKey(statusChange => statusChange.Id);

        builder.Property(statusChange => statusChange.Id).ValueGeneratedNever();
        builder.Property(statusChange => statusChange.Action).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(statusChange => statusChange.Reason).HasMaxLength(500);
        builder.Property(statusChange => statusChange.OperatorId).IsRequired();
        builder.Property(statusChange => statusChange.OccurredAt).IsRequired();

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(statusChange => statusChange.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(statusChange => new { statusChange.AccountId, statusChange.OccurredAt });
    }
}
