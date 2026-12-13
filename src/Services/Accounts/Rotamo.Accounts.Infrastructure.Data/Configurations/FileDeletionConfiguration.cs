using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Infrastructure.Persistence.Configurations;

namespace Rotamo.Accounts.Infrastructure.Data.Configurations;

/// <summary>The mapping of <see cref="FileDeletion"/>.</summary>
internal sealed class FileDeletionConfiguration : EntityConfiguration<FileDeletion>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<FileDeletion> builder)
    {
        builder.ToTable("FileDeletions");
        builder.HasKey(fileDeletion => fileDeletion.FileId);

        // The identifier is the file, which Files created, so the database never generates it.
        builder.Property(fileDeletion => fileDeletion.FileId).ValueGeneratedNever();
        builder.Property(fileDeletion => fileDeletion.RequestedAt).IsRequired();

        builder.HasIndex(fileDeletion => fileDeletion.RequestedAt);
    }
}
