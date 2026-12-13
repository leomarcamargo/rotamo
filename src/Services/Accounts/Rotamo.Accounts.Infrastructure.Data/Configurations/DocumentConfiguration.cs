using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Infrastructure.Persistence.Configurations;

namespace Rotamo.Accounts.Infrastructure.Data.Configurations;

/// <summary>The mapping of <see cref="Document"/>.</summary>
internal sealed class DocumentConfiguration : EntityConfiguration<Document>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("Documents");
        builder.HasKey(document => document.Id);

        builder.Property(document => document.Id).ValueGeneratedNever();
        builder.Property(document => document.Type).IsRequired().HasConversion<string>().HasMaxLength(30);
        builder.Property(document => document.Number).IsRequired().HasMaxLength(32);
        builder.Ignore(document => document.IsCurrent);

        // The documents go with the account. The files of their scans are deleted in Files before the account is.
        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(document => document.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(document => document.Parameters)
            .WithOne()
            .HasForeignKey(parameter => parameter.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(document => document.Parameters).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(document => new { document.AccountId, document.SubmittedAt });

        // The database guarantees one current document of each type per account, even when two requests race.
        builder.HasIndex(document => new { document.AccountId, document.Type })
            .IsUnique()
            .HasFilter($"[{nameof(Document.SupersededAt)}] IS NULL")
            .HasDatabaseName("UX_Documents_AccountId_Type_Current");
    }
}
