using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Commands.AddPaymentMethod;

/// <summary>Adds a tokenized payment method to an account. The first one of an account becomes the default.</summary>
/// <param name="AccountId">The account.</param>
/// <param name="Token">The token issued by the gateway, which starts with <c>tok_</c>.</param>
/// <param name="Brand">The card brand.</param>
/// <param name="LastFour">The last four digits of the card.</param>
public sealed record AddPaymentMethodCommand(
    Guid AccountId,
    string Token,
    string Brand,
    string LastFour) : IRequest<PaymentMethodSummaryDto>;
