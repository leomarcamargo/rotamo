using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Infrastructure.Data.Contexts;
using Rotamo.Accounts.Infrastructure.Data.Repositories;
using Rotamo.Infrastructure.Persistence.Extensions;

namespace Rotamo.Accounts.Infrastructure.Data.Extensions;

/// <summary>Registration of the Accounts persistence.</summary>
public static class AccountsDataExtensions
{
    /// <summary>The connection string name of the Accounts database.</summary>
    public const string ConnectionStringName = "accounts-db";

    /// <summary>Adds the database context and the repositories.</summary>
    /// <param name="builder">The application builder.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IHostApplicationBuilder AddAccountsData(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddServiceDbContext<AccountsDbContext>(ConnectionStringName);
        builder.Services.AddScoped<IAccountRepository, AccountRepository>();
        builder.Services.AddScoped<IAccountStatusChangeRepository, AccountStatusChangeRepository>();
        builder.Services.AddScoped<IPaymentMethodRepository, PaymentMethodRepository>();
        builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
        builder.Services.AddScoped<IFileDeletionRepository, FileDeletionRepository>();

        return builder;
    }
}
