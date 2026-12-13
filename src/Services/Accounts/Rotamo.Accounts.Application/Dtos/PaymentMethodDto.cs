namespace Rotamo.Accounts.Application.Dtos;

/// <summary>The payment method as read by the services that charge the account. It carries the token.</summary>
/// <param name="AccountId">The account that owns the payment method.</param>
/// <param name="Token">The token issued by the payment gateway.</param>
/// <param name="Brand">The card brand.</param>
/// <param name="LastFour">The last four digits of the card.</param>
public sealed record PaymentMethodDto(
    Guid AccountId,
    string Token,
    string Brand,
    string LastFour);
