namespace Rotamo.Accounts.Application.Dtos;

/// <summary>The payment method as shown to the account and to operators. The token is not part of it.</summary>
/// <param name="Brand">The card brand.</param>
/// <param name="LastFour">The last four digits of the card.</param>
/// <param name="AddedAt">When the payment method was set.</param>
public sealed record PaymentMethodSummaryDto(
    string Brand,
    string LastFour,
    DateTimeOffset AddedAt);
