using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Infrastructure.Data.Contexts;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Infrastructure.Data.Repositories;

/// <summary>The SQL Server implementation of <see cref="IPaymentMethodRepository"/>.</summary>
/// <param name="accountsDbContext">The database context.</param>
internal sealed class PaymentMethodRepository(AccountsDbContext accountsDbContext) : IPaymentMethodRepository
{
    // SQL Server error numbers of a duplicate in a unique index and in a unique or primary key constraint.
    private const int DuplicateIndexKey = 2601;
    private const int DuplicateConstraintKey = 2627;

    /// <inheritdoc />
    public async Task<IReadOnlyList<PaymentMethod>> ListByAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken) =>
        await accountsDbContext.PaymentMethods
            .AsNoTracking()
            .Where(paymentMethod => paymentMethod.AccountId == accountId)
            .OrderByDescending(paymentMethod => paymentMethod.IsDefault)
            .ThenBy(paymentMethod => paymentMethod.AddedAt)
            .ThenBy(paymentMethod => paymentMethod.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<PaymentMethod?> GetDefaultAsync(
        Guid accountId,
        CancellationToken cancellationToken) =>
        accountsDbContext.PaymentMethods
            .AsNoTracking()
            .FirstOrDefaultAsync(
                paymentMethod => paymentMethod.AccountId == accountId && paymentMethod.IsDefault,
                cancellationToken);

    /// <inheritdoc />
    public Task<bool> AnyAsync(
        Guid accountId,
        CancellationToken cancellationToken) =>
        accountsDbContext.PaymentMethods.AnyAsync(paymentMethod => paymentMethod.AccountId == accountId, cancellationToken);

    /// <inheritdoc />
    public async Task AddAsync(
        PaymentMethod paymentMethod,
        CancellationToken cancellationToken)
    {
        accountsDbContext.PaymentMethods.Add(paymentMethod);

        try
        {
            await accountsDbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: DuplicateIndexKey or DuplicateConstraintKey })
        {
            accountsDbContext.ChangeTracker.Clear();
            throw new BusinessException("The payment methods of the account were changed by another request. Try again");
        }
    }

    /// <inheritdoc />
    public async Task<bool> SetDefaultAsync(
        Guid accountId,
        Guid paymentMethodId,
        CancellationToken cancellationToken)
    {
        var exists = await accountsDbContext.PaymentMethods
            .AnyAsync(
                paymentMethod => paymentMethod.AccountId == accountId && paymentMethod.Id == paymentMethodId,
                cancellationToken);

        if (!exists)
            return false;

        // One statement swaps the default, so the unique index never sees two defaults.
        await accountsDbContext.PaymentMethods
            .Where(paymentMethod => paymentMethod.AccountId == accountId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(paymentMethod => paymentMethod.IsDefault, paymentMethod => paymentMethod.Id == paymentMethodId),
                cancellationToken);

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> RemoveAsync(
        Guid accountId,
        Guid paymentMethodId,
        CancellationToken cancellationToken)
    {
        // The context retries transient failures, so a transaction of our own has to run inside its execution strategy.
        var strategy = accountsDbContext.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await accountsDbContext.Database.BeginTransactionAsync(cancellationToken);

            var wasDefault = await accountsDbContext.PaymentMethods
                .Where(paymentMethod => paymentMethod.AccountId == accountId && paymentMethod.Id == paymentMethodId)
                .Select(paymentMethod => (bool?)paymentMethod.IsDefault)
                .FirstOrDefaultAsync(cancellationToken);

            if (wasDefault is null)
                return false;

            await accountsDbContext.PaymentMethods
                .Where(paymentMethod => paymentMethod.Id == paymentMethodId)
                .ExecuteDeleteAsync(cancellationToken);

            if (wasDefault.Value)
                await PromoteOldestAsync(accountId, cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return true;
        });
    }

    private async Task PromoteOldestAsync(
        Guid accountId,
        CancellationToken cancellationToken)
    {
        var oldestId = await accountsDbContext.PaymentMethods
            .Where(paymentMethod => paymentMethod.AccountId == accountId)
            .OrderBy(paymentMethod => paymentMethod.AddedAt)
            .ThenBy(paymentMethod => paymentMethod.Id)
            .Select(paymentMethod => (Guid?)paymentMethod.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (oldestId is null)
            return;

        await accountsDbContext.PaymentMethods
            .Where(paymentMethod => paymentMethod.Id == oldestId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(paymentMethod => paymentMethod.IsDefault, true),
                cancellationToken);
    }
}
