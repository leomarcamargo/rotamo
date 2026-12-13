namespace Rotamo.Accounts.Domain.ValueObjects;

/// <summary>
/// The tokenized payment method of an account. Only the token and the data to show it are kept: the card number never
/// reaches Rotamo, and the simulated gateway that issues the token arrives in release v0.6.
/// </summary>
/// <param name="Token">The token issued by the gateway, such as <c>tok_visa_4242</c>.</param>
/// <param name="Brand">The card brand.</param>
/// <param name="LastFour">The last four digits of the card.</param>
/// <param name="AddedAt">When the payment method was set.</param>
public sealed record PaymentMethod(
    string Token,
    string Brand,
    string LastFour,
    DateTimeOffset AddedAt);
