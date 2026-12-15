using Microsoft.EntityFrameworkCore;
using Rotamo.Infrastructure.CrossCutting.Messaging.Configurations;

namespace Rotamo.Infrastructure.CrossCutting.Messaging.Extensions;

/// <summary>Adds the messaging tables to the model of a service.</summary>
public static class MessagingModelBuilderExtensions
{
    /// <summary>
    /// Maps <c>OutboxMessages</c>, <c>InboxMessages</c> and <c>DeadLetters</c>. Call it in <c>OnModelCreating</c> after
    /// the default schema is set, then generate a migration for the service.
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
