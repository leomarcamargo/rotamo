using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Infrastructure.Persistence.Configurations;

namespace Rotamo.Accounts.Infrastructure.Data.Configurations;

/// <summary>The mapping of <see cref="DocumentParameter"/>.</summary>
internal sealed class DocumentParameterConfiguration : EntityConfiguration<DocumentParameter>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<DocumentParameter> builder)
    {
        builder.ToTable("DocumentParameters");
        builder.HasKey(parameter => parameter.Id);

        builder.Property(parameter => parameter.Id).ValueGeneratedNever();
        builder.Property(parameter => parameter.Key).IsRequired().HasMaxLength(100);
        builder.Property(parameter => parameter.Value).IsRequired().HasMaxLength(200);

        // A document carries each parameter once.
        builder.HasIndex(parameter => new { parameter.DocumentId, parameter.Key }).IsUnique();
    }
}
