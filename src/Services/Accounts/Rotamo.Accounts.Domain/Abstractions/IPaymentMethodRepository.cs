using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Domain.Abstractions;

/// <summary>Stores the payment methods of the accounts.</summary>
public interface IPaymentMethodRepository
{
    /// <summary>Lists the payment methods of an account, the default first and then the oldest first.</summary>
    /// <param name="accountId">The account.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The payment methods, none when the account has none.</returns>
    Task<IReadOnlyList<PaymentMethod>> ListByAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken);

    /// <summary>Reads the default payment method of an account.</summary>
    /// <param name="accountId">The account.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The default payment method, or <see langword="null"/> when the account has none.</returns>
    Task<PaymentMethod?> GetDefaultAsync(
        Guid accountId,
        CancellationToken cancellationToken);

    /// <summary>Tells whether an account has at least one payment method.</summary>
    /// <param name="accountId">The account.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><see langword="true"/> when the account has one.</returns>
    Task<bool> AnyAsync(
        Guid accountId,
        CancellationToken cancellationToken);

    /// <summary>Adds a payment method and saves it.</summary>
    /// <param name="paymentMethod">The new payment method.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes when it is saved.</returns>
    /// <exception cref="BusinessException">The account got another default payment method meanwhile.</exception>
    Task AddAsync(
        PaymentMethod paymentMethod,
        CancellationToken cancellationToken);

    /// <summary>Makes one payment method the default of its account and every other one a non-default, in one step.</summary>
    /// <param name="accountId">The account.</param>
    /// <param name="paymentMethodId">The payment method that becomes the default.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><see langword="true"/> when the account has that payment method.</returns>
    Task<bool> SetDefaultAsync(
        Guid accountId,
        Guid paymentMethodId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Removes a payment method. When it was the default, the oldest payment method that remains becomes the default, in
    /// the same transaction, so an account with payment methods always has exactly one default.
    /// </summary>
    /// <param name="accountId">The account.</param>
    /// <param name="paymentMethodId">The payment method to remove.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><see langword="true"/> when the account had that payment method.</returns>
    Task<bool> RemoveAsync(
        Guid accountId,
        Guid paymentMethodId,
        CancellationToken cancellationToken);
}
