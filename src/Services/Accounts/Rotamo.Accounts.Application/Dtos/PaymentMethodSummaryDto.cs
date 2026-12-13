namespace Rotamo.Accounts.Application.Dtos;

/// <summary>A payment method as shown to the account and to operators. The token is not part of it.</summary>
/// <param name="Id">The identifier of the payment method.</param>
/// <param name="Brand">The card brand.</param>
/// <param name="LastFour">The last four digits of the card.</param>
/// <param name="IsDefault">Whether this is the payment method that is charged.</param>
/// <param name="AddedAt">When the payment method was added.</param>
public sealed record PaymentMethodSummaryDto(
    Guid Id,
    string Brand,
    string LastFour,
    bool IsDefault,
    DateTimeOffset AddedAt);
