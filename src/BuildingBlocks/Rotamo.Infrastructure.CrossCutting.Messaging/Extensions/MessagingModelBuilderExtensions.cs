using Microsoft.EntityFrameworkCore;
using Rotamo.Infrastructure.CrossCutting.Messaging.Configurations;

namespace Rotamo.Infrastructure.CrossCutting.Messaging.Extensions;

/// <summary>Adds the messaging tables to the model of a service.</summary>
public static class MessagingModelBuilderExtensions
{
    /// <summary>
    /// Maps <c>OutboxMessages</c>, <c>InboxMessages</c> and <c>DeadLetters</c> in the <c>messaging</c> schema, whatever the
    /// default schema of the context is. Call it in <c>OnModelCreating</c>, then generate a migration for the service.
    /// </summary>
    /// <param name="modelBuilder">The model builder of the service context.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static ModelBuilder ApplyMessaging(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new DeadLetterConfiguration());

        return modelBuilder;
    }
}
