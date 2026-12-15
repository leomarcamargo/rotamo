using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rotamo.Infrastructure.CrossCutting.Messaging.Records;
using Rotamo.Infrastructure.Persistence.Configurations;

namespace Rotamo.Infrastructure.CrossCutting.Messaging.Configurations;

/// <summary>Maps <see cref="OutboxMessage"/>.</summary>
internal sealed class OutboxMessageConfiguration : EntityConfiguration<OutboxMessage>
{
    /// <summary>The name of the index the publisher reads.</summary>
    public const string PendingIndexName = "IX_OutboxMessages_Pending";

    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages", MessagingSchema.Name);
        builder.HasKey(outboxMessage => outboxMessage.Id);
        builder.Property(outboxMessage => outboxMessage.Id).ValueGeneratedNever();
        builder.Property(outboxMessage => outboxMessage.Exchange).IsRequired().HasMaxLength(200);
        builder.Property(outboxMessage => outboxMessage.Type).IsRequired().HasMaxLength(200);
        builder.Property(outboxMessage => outboxMessage.Source).IsRequired().HasMaxLength(200);
        builder.Property(outboxMessage => outboxMessage.OccurredAt).IsRequired();
        builder.Property(outboxMessage => outboxMessage.Subject).IsRequired().HasMaxLength(200);
        builder.Property(outboxMessage => outboxMessage.CorrelationId).IsRequired().HasMaxLength(200);
        builder.Property(outboxMessage => outboxMessage.Traceparent).HasMaxLength(100);
        builder.Property(outboxMessage => outboxMessage.AggregateVersion).IsRequired();
        builder.Property(outboxMessage => outboxMessage.Body).IsRequired();
        builder.Property(outboxMessage => outboxMessage.CreatedAt).IsRequired();
        builder.Property(outboxMessage => outboxMessage.PublishedAt);
        builder.Property(outboxMessage => outboxMessage.Attempts).IsRequired();
        builder.Property(outboxMessage => outboxMessage.LastError).HasMaxLength(OutboxMessage.MaxErrorLength);

        // The publisher only reads what was not published yet, oldest first.
        builder.HasIndex(outboxMessage => outboxMessage.CreatedAt, PendingIndexName)
            .HasFilter("[PublishedAt] IS NULL");
    }
}
