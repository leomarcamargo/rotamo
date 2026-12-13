using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Commands.SetPaymentMethod;

/// <summary>Sets the tokenized payment method of an account.</summary>
/// <param name="AccountId">The account.</param>
/// <param name="Token">The token issued by the gateway, which starts with <c>tok_</c>.</param>
/// <param name="Brand">The card brand.</param>
/// <param name="LastFour">The last four digits of the card.</param>
public sealed record SetPaymentMethodCommand(
    Guid AccountId,
    string Token,
    string Brand,
    string LastFour) : IRequest<AccountDto>;
