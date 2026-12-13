using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rotamo.Files.Domain.Entities;
using Rotamo.Infrastructure.Persistence.Configurations;

namespace Rotamo.Files.Infrastructure.Data.Configurations;

/// <summary>The mapping of <see cref="StoredFile"/>.</summary>
internal sealed class StoredFileConfiguration : EntityConfiguration<StoredFile>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<StoredFile> builder)
    {
        builder.ToTable("Files");
        builder.HasKey(storedFile => storedFile.Id);

        builder.Property(storedFile => storedFile.Id).ValueGeneratedNever();
        builder.Property(storedFile => storedFile.Folder).IsRequired().HasMaxLength(63);
        builder.Property(storedFile => storedFile.BlobName).IsRequired().HasMaxLength(200);
        builder.Property(storedFile => storedFile.OriginalName).IsRequired().HasMaxLength(255);
        builder.Property(storedFile => storedFile.ContentType).IsRequired().HasMaxLength(100);
        builder.Property(storedFile => storedFile.Size).IsRequired();
        builder.Property(storedFile => storedFile.Sha256).IsRequired().HasMaxLength(64).IsFixedLength();
        builder.Property(storedFile => storedFile.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(storedFile => storedFile.OwnerId).IsRequired();
        builder.Property(storedFile => storedFile.UploadedBy).IsRequired().HasMaxLength(100);

        builder.HasIndex(storedFile => new { storedFile.Folder, storedFile.BlobName }).IsUnique();
        builder.HasIndex(storedFile => new { storedFile.OwnerId, storedFile.Folder });

        // The cleanup looks for the pending files that expired.
        builder.HasIndex(storedFile => storedFile.ExpiresAt)
            .HasFilter("[ExpiresAt] IS NOT NULL")
            .HasDatabaseName("IX_Files_ExpiresAt_Pending");
    }
}
