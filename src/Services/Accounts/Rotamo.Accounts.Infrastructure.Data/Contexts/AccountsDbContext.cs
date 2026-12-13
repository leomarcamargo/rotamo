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

    /// <summary>The documents of the accounts.</summary>
    public DbSet<Document> Documents => Set<Document>();

    /// <summary>The parameters of the documents.</summary>
    public DbSet<DocumentParameter> DocumentParameters => Set<DocumentParameter>();

    /// <summary>The files that wait to be deleted in the Files service.</summary>
    public DbSet<FileDeletion> FileDeletions => Set<FileDeletion>();

    /// <summary>The status history of the accounts.</summary>
    public DbSet<AccountStatusChange> AccountStatusChanges => Set<AccountStatusChange>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.HasDefaultSchema("domain");
        modelBuilder.ApplyConfiguration(new AccountConfiguration());
        modelBuilder.ApplyConfiguration(new PaymentMethodConfiguration());
        modelBuilder.ApplyConfiguration(new DocumentConfiguration());
        modelBuilder.ApplyConfiguration(new DocumentParameterConfiguration());
        modelBuilder.ApplyConfiguration(new FileDeletionConfiguration());
        modelBuilder.ApplyConfiguration(new AccountStatusChangeConfiguration());
    }
}
