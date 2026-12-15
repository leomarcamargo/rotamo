using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rotamo.Infrastructure.CrossCutting.Messaging.Records;
using Rotamo.Infrastructure.Persistence.Configurations;

namespace Rotamo.Infrastructure.CrossCutting.Messaging.Configurations;

/// <summary>Maps <see cref="DeadLetter"/>.</summary>
internal sealed class DeadLetterConfiguration : EntityConfiguration<DeadLetter>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<DeadLetter> builder)
    {
        builder.ToTable("DeadLetters", MessagingSchema.Name);
        builder.HasKey(deadLetter => deadLetter.Id);
        builder.Property(deadLetter => deadLetter.Id).ValueGeneratedNever();
        builder.Property(deadLetter => deadLetter.Queue).IsRequired().HasMaxLength(200);
        builder.Property(deadLetter => deadLetter.MessageId);
        builder.Property(deadLetter => deadLetter.Type).HasMaxLength(200);
        builder.Property(deadLetter => deadLetter.Source).HasMaxLength(200);
        builder.Property(deadLetter => deadLetter.OccurredAt);
        builder.Property(deadLetter => deadLetter.Subject).HasMaxLength(200);
        builder.Property(deadLetter => deadLetter.CorrelationId).HasMaxLength(200);
        builder.Property(deadLetter => deadLetter.Traceparent).HasMaxLength(100);
        builder.Property(deadLetter => deadLetter.AggregateVersion);
        builder.Property(deadLetter => deadLetter.Body).IsRequired();
        builder.Property(deadLetter => deadLetter.Error).IsRequired().HasMaxLength(DeadLetter.MaxErrorLength);
        builder.Property(deadLetter => deadLetter.Attempt).IsRequired();
        builder.Property(deadLetter => deadLetter.CreatedAt).IsRequired();

        // Operators list the newest first and look a message up by its id.
        builder.HasIndex(deadLetter => deadLetter.CreatedAt);
        builder.HasIndex(deadLetter => deadLetter.MessageId);
    }
}
