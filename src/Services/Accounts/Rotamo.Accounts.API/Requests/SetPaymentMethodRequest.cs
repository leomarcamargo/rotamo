namespace Rotamo.Accounts.API.Requests;

/// <summary>The body of the request to set the payment method.</summary>
/// <param name="Token">The token issued by the gateway, which starts with <c>tok_</c>.</param>
/// <param name="Brand">The card brand.</param>
/// <param name="LastFour">The last four digits of the card.</param>
public sealed record SetPaymentMethodRequest(
    string Token,
    string Brand,
    string LastFour);
