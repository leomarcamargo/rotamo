using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Infrastructure.Data.Configurations;
using Rotamo.Accounts.Infrastructure.Data.Contexts;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Infrastructure.Data.Repositories;

/// <summary>The SQL Server implementation of <see cref="IPaymentMethodRepository"/>.</summary>
/// <param name="accountsDbContext">The database context.</param>
/// <param name="timeProvider">The clock, for the rows that a bulk update changes without the audit interceptor.</param>
internal sealed class PaymentMethodRepository(
    AccountsDbContext accountsDbContext,
    TimeProvider timeProvider) : IPaymentMethodRepository
{
    // SQL Server error numbers of a duplicate in a unique index and in a unique or primary key constraint.
    private const int DuplicateIndexKey = 2601;
    private const int DuplicateConstraintKey = 2627;

    // SQL Server error number of a foreign key violation.
    private const int ForeignKeyViolation = 547;

    // The error number that the lock statement raises when it could not take the lock in time.
    private const int LockNotGranted = 50001;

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
    public async Task AddAsync(
        PaymentMethod paymentMethod,
        CancellationToken cancellationToken)
    {
        // The context retries transient failures, so a transaction of our own has to run inside its execution strategy.
        var strategy = accountsDbContext.Database.CreateExecutionStrategy();

        try
        {
            await strategy.ExecuteAsync(async () =>
            {
                // A retry starts from a clean tracker, so the payment method is not added twice.
                accountsDbContext.ChangeTracker.Clear();
                await using var transaction = await accountsDbContext.Database.BeginTransactionAsync(cancellationToken);

                // Adding and removing take the same lock, so the check below never overlaps a removal: an account with
                // payment methods always ends with a default.
                await LockAccountAsync(paymentMethod.AccountId, cancellationToken);

                // The limit is counted under the lock, so two additions that run together cannot both pass it.
                var count = await accountsDbContext.PaymentMethods.CountAsync(
                    other => other.AccountId == paymentMethod.AccountId,
                    cancellationToken);

                if (count >= PaymentMethod.MaximumPerAccount)
                    throw new BusinessException($"An account may hold at most {PaymentMethod.MaximumPerAccount} payment methods");

                accountsDbContext.PaymentMethods.Add(paymentMethod);
                await accountsDbContext.SaveChangesAsync(cancellationToken);
                await EnsureDefaultAsync(paymentMethod.AccountId, cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            });
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: ForeignKeyViolation })
        {
            // The account was deleted after the caller checked that it exists.
            accountsDbContext.ChangeTracker.Clear();
            throw new EntityNotFoundException(nameof(Account), paymentMethod.AccountId);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: DuplicateIndexKey or DuplicateConstraintKey } sqlException)
        {
            accountsDbContext.ChangeTracker.Clear();

            var isSameToken = sqlException.Message.Contains(PaymentMethodConfiguration.TokenIndexName, StringComparison.Ordinal);
            var message = isSameToken
                ? "The payment method was already added to the account"
                : "The payment methods of the account were changed by another request. Try again";

            throw new BusinessException(message);
        }
        catch (SqlException exception) when (exception.Number == LockNotGranted)
        {
            accountsDbContext.ChangeTracker.Clear();
            throw new BusinessException("The payment methods of the account are being changed by another request. Try again");
        }
    }

    /// <inheritdoc />
    public async Task<bool> SetDefaultAsync(
        Guid accountId,
        Guid paymentMethodId,
        CancellationToken cancellationToken)
    {
        // The context retries transient failures, so a transaction of our own has to run inside its execution strategy.
        var strategy = accountsDbContext.Database.CreateExecutionStrategy();

        try
        {
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await accountsDbContext.Database.BeginTransactionAsync(cancellationToken);

                // Under the same lock as adding and removing, so a removal cannot delete the new default between the
                // check and the swap.
                await LockAccountAsync(accountId, cancellationToken);

                var isDefault = await accountsDbContext.PaymentMethods
                    .Where(paymentMethod => paymentMethod.AccountId == accountId && paymentMethod.Id == paymentMethodId)
                    .Select(paymentMethod => (bool?)paymentMethod.IsDefault)
                    .FirstOrDefaultAsync(cancellationToken);

                if (isDefault is null)
                    return false;

                if (isDefault.Value)
                    return true;

                // One statement swaps the default, so the unique index never sees two defaults. Only the two rows that
                // change are touched, and ExecuteUpdate skips the audit interceptor, so the time is set here.
                var now = timeProvider.GetUtcNow();
                await accountsDbContext.PaymentMethods
                    .Where(paymentMethod =>
                        paymentMethod.AccountId == accountId &&
                        ((paymentMethod.IsDefault && paymentMethod.Id != paymentMethodId) ||
                         (!paymentMethod.IsDefault && paymentMethod.Id == paymentMethodId)))
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(paymentMethod => paymentMethod.IsDefault, paymentMethod => paymentMethod.Id == paymentMethodId)
                            .SetProperty(paymentMethod => paymentMethod.UpdatedAt, now),
                        cancellationToken);

                await transaction.CommitAsync(cancellationToken);
                return true;
            });
        }
        catch (SqlException exception) when (exception.Number == LockNotGranted)
        {
            throw new BusinessException("The payment methods of the account are being changed by another request. Try again");
        }
    }

    /// <inheritdoc />
    public async Task<bool> RemoveAsync(
        Guid accountId,
        Guid paymentMethodId,
        CancellationToken cancellationToken)
    {
        // The context retries transient failures, so a transaction of our own has to run inside its execution strategy.
        var strategy = accountsDbContext.Database.CreateExecutionStrategy();

        try
        {
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await accountsDbContext.Database.BeginTransactionAsync(cancellationToken);
                await LockAccountAsync(accountId, cancellationToken);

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
                    await EnsureDefaultAsync(accountId, cancellationToken);

                await transaction.CommitAsync(cancellationToken);
                return true;
            });
        }
        catch (SqlException exception) when (exception.Number == LockNotGranted)
        {
            throw new BusinessException("The payment methods of the account are being changed by another request. Try again");
        }
    }

    // Takes a lock that lives as long as the current transaction and is named after the account, so the requests that add
    // or remove its payment methods run one after the other. Other accounts are not affected.
    private async Task LockAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken)
    {
        var resource = $"payment-methods:{accountId}";

        await accountsDbContext.Database.ExecuteSqlAsync(
            $"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;
            IF @result < 0 THROW 50001, N'The payment methods of the account are busy', 1;
            """,
            cancellationToken);
    }

    // Makes the oldest payment method the default when the account has payment methods and none is the default. The
    // guard is part of the statement, so two callers that run it together never produce two defaults.
    private async Task EnsureDefaultAsync(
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

        var now = timeProvider.GetUtcNow();
        try
        {
            await accountsDbContext.PaymentMethods
                .Where(paymentMethod =>
                    paymentMethod.Id == oldestId &&
                    !accountsDbContext.PaymentMethods.Any(other => other.AccountId == accountId && other.IsDefault))
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(paymentMethod => paymentMethod.IsDefault, true)
                        .SetProperty(paymentMethod => paymentMethod.UpdatedAt, now),
                    cancellationToken);
        }
        catch (SqlException exception) when (exception.Number is DuplicateIndexKey or DuplicateConstraintKey)
        {
            // Another request made a default meanwhile, which is what this step wanted.
        }
    }
}
