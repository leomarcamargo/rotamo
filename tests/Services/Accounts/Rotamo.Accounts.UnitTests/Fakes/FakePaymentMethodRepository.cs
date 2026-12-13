using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;

namespace Rotamo.Accounts.UnitTests.Fakes;

/// <summary>
/// A payment method repository in memory. Swapping the default and promoting another one after a removal are single
/// database statements, so they are covered by the integration tests; here they only report whether the method exists.
/// </summary>
public sealed class FakePaymentMethodRepository : IPaymentMethodRepository
{
    /// <summary>Gets the payment methods that are stored.</summary>
    public List<PaymentMethod> Stored { get; } = [];

    public Task<IReadOnlyList<PaymentMethod>> ListByAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PaymentMethod>>(
            [.. Stored.Where(paymentMethod => paymentMethod.AccountId == accountId).OrderByDescending(paymentMethod => paymentMethod.IsDefault)]);

    public Task<PaymentMethod?> GetDefaultAsync(
        Guid accountId,
        CancellationToken cancellationToken) =>
        Task.FromResult(Stored.FirstOrDefault(paymentMethod => paymentMethod.AccountId == accountId && paymentMethod.IsDefault));

    public Task<bool> AnyAsync(
        Guid accountId,
        CancellationToken cancellationToken) =>
        Task.FromResult(Stored.Any(paymentMethod => paymentMethod.AccountId == accountId));

    public Task AddAsync(
        PaymentMethod paymentMethod,
        CancellationToken cancellationToken)
    {
        Stored.Add(paymentMethod);
        return Task.CompletedTask;
    }

    public Task<bool> SetDefaultAsync(
        Guid accountId,
        Guid paymentMethodId,
        CancellationToken cancellationToken) =>
        Task.FromResult(Stored.Any(paymentMethod => paymentMethod.AccountId == accountId && paymentMethod.Id == paymentMethodId));

    public Task<bool> RemoveAsync(
        Guid accountId,
        Guid paymentMethodId,
        CancellationToken cancellationToken) =>
        Task.FromResult(Stored.RemoveAll(paymentMethod => paymentMethod.AccountId == accountId && paymentMethod.Id == paymentMethodId) > 0);
}
