using Mediator;

namespace Rotamo.Accounts.Application.Commands.SetDefaultPaymentMethod;

/// <summary>Makes a payment method the one that is charged.</summary>
/// <param name="AccountId">The account.</param>
/// <param name="PaymentMethodId">The payment method that becomes the default.</param>
public sealed record SetDefaultPaymentMethodCommand(
    Guid AccountId,
    Guid PaymentMethodId) : IRequest;
