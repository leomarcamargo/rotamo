using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rotamo.Infrastructure.CrossCutting.Messaging.Records;
using Rotamo.Infrastructure.Persistence.Configurations;

namespace Rotamo.Infrastructure.CrossCutting.Messaging.Configurations;

/// <summary>Maps <see cref="InboxMessage"/>.</summary>
internal sealed class InboxMessageConfiguration : EntityConfiguration<InboxMessage>
{
    /// <inheritdoc />
    protected override void ConfigureEntity(EntityTypeBuilder<InboxMessage> builder)
    {
        builder.ToTable("InboxMessages", MessagingSchema.Name);

        // The key is what makes a repeated message a single effect: a second insert fails.
        builder.HasKey(inboxMessage => new { inboxMessage.Consumer, inboxMessage.MessageId });
        builder.Property(inboxMessage => inboxMessage.Consumer).IsRequired().HasMaxLength(200);
        builder.Property(inboxMessage => inboxMessage.MessageId).ValueGeneratedNever();
        builder.Property(inboxMessage => inboxMessage.ProcessedAt).IsRequired();
    }
}
