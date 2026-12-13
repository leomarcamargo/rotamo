using Microsoft.EntityFrameworkCore;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Infrastructure.Data.Configurations;

namespace Rotamo.Accounts.Infrastructure.Data.Contexts;

/// <summary>The database of the Accounts service.</summary>
/// <param name="options">The context options.</param>
public sealed class AccountsDbContext(DbContextOptions<AccountsDbContext> options) : DbContext(options)
{
    /// <summary>The accounts.</summary>
    public DbSet<Account> Accounts => Set<Account>();

    /// <summary>The payment methods.</summary>
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();

    /// <summary>The status history of the accounts.</summary>
    public DbSet<AccountStatusChange> AccountStatusChanges => Set<AccountStatusChange>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.HasDefaultSchema("domain");
        modelBuilder.ApplyConfiguration(new AccountConfiguration());
        modelBuilder.ApplyConfiguration(new PaymentMethodConfiguration());
        modelBuilder.ApplyConfiguration(new AccountStatusChangeConfiguration());
    }
}
