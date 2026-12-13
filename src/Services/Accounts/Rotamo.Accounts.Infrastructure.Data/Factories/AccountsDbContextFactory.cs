using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Rotamo.Accounts.Infrastructure.Data.Contexts;

namespace Rotamo.Accounts.Infrastructure.Data.Factories;

/// <summary>Creates the context for the <c>dotnet ef</c> tools, so adding a migration needs no running service.</summary>
internal sealed class AccountsDbContextFactory : IDesignTimeDbContextFactory<AccountsDbContext>
{
    /// <inheritdoc />
    public AccountsDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<AccountsDbContext>()
            .UseSqlServer("Server=localhost,14333;Database=accounts-db;Integrated Security=true")
            .Options);
}
