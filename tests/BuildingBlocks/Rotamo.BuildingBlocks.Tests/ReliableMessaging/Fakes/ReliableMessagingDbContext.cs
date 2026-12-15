using Microsoft.EntityFrameworkCore;
using Rotamo.Infrastructure.CrossCutting.Messaging.Extensions;

namespace Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fakes;

/// <summary>A service context: one business table and the messaging tables, in the <c>domain</c> schema.</summary>
internal sealed class ReliableMessagingDbContext(DbContextOptions<ReliableMessagingDbContext> options) : DbContext(options)
{
    public DbSet<Effect> Effects => Set<Effect>();

    /// <summary>Creates a context over a database.</summary>
    /// <param name="connectionString">The connection string.</param>
    /// <returns>A new context, which the caller disposes.</returns>
    public static ReliableMessagingDbContext Create(string connectionString) =>
        new(new DbContextOptionsBuilder<ReliableMessagingDbContext>().UseSqlServer(connectionString).Options);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("domain");
        modelBuilder.Entity<Effect>(builder =>
        {
            builder.ToTable("Effects");
            builder.HasKey(effect => effect.Id);
            builder.Property(effect => effect.Id).ValueGeneratedNever();
            builder.Property(effect => effect.MessageId).IsRequired();
        });
        modelBuilder.ApplyMessaging();
    }
}
