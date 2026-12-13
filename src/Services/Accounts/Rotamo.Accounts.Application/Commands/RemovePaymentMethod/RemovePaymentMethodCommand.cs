using Mediator;

namespace Rotamo.Accounts.Application.Commands.RemovePaymentMethod;

/// <summary>Removes a payment method. When it was the default, the oldest one that remains becomes the default.</summary>
/// <param name="AccountId">The account.</param>
/// <param name="PaymentMethodId">The payment method to remove.</param>
public sealed record RemovePaymentMethodCommand(
    Guid AccountId,
    Guid PaymentMethodId) : IRequest;
