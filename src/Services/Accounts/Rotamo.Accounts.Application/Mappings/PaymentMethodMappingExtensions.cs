using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Domain.Entities;

namespace Rotamo.Accounts.Application.Mappings;

/// <summary>Maps payment methods to what the use cases return.</summary>
internal static class PaymentMethodMappingExtensions
{
    /// <summary>Maps a payment method for the account and the operators, without the token.</summary>
    /// <param name="paymentMethod">The payment method.</param>
    /// <returns>The DTO.</returns>
    public static PaymentMethodSummaryDto ToSummaryDto(this PaymentMethod paymentMethod) =>
        new(
            paymentMethod.Id,
            paymentMethod.Brand,
            paymentMethod.LastFour,
            paymentMethod.IsDefault,
            paymentMethod.AddedAt);
}
