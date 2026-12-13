using System.Globalization;
using Rotamo.Domain.Core.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Domain.Entities;

/// <summary>
/// A tokenized payment method of an account. Only the token and the data to show it are kept: the card number never
/// reaches Rotamo, and the simulated gateway that issues the token arrives in release v0.6. An account has several, and
/// exactly one is the default.
/// </summary>
public sealed class PaymentMethod : AuditableEntity
{
    private const int LastFourLength = 4;
    private const string TokenPrefix = "tok_";

    /// <summary>The most payment methods one account may hold.</summary>
    public const int MaximumPerAccount = 5;

    // Used by Entity Framework.
    private PaymentMethod()
    {
    }

    /// <summary>The identifier.</summary>
    public Guid Id { get; private set; }

    /// <summary>The account that owns the payment method.</summary>
    public Guid AccountId { get; private set; }

    /// <summary>The token issued by the gateway, such as <c>tok_visa_4242</c>.</summary>
    public string Token { get; private set; } = string.Empty;

    /// <summary>The card brand.</summary>
    public string Brand { get; private set; } = string.Empty;

    /// <summary>The last four digits of the card.</summary>
    public string LastFour { get; private set; } = string.Empty;

    /// <summary>Whether this is the payment method that is charged.</summary>
    public bool IsDefault { get; private set; }

    /// <summary>When the payment method was added.</summary>
    public DateTimeOffset AddedAt { get; private set; }

    /// <summary>Creates a payment method from a token that a gateway issued.</summary>
    /// <param name="accountId">The account that owns it.</param>
    /// <param name="token">The payment token, which starts with <c>tok_</c>.</param>
    /// <param name="brand">The card brand.</param>
    /// <param name="lastFour">The last four digits of the card.</param>
    /// <param name="isDefault">Whether it is the default, which it is when it is the first of the account.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <returns>The new payment method.</returns>
    /// <exception cref="BusinessException">The token or the last digits are not acceptable.</exception>
    public static PaymentMethod Create(
        Guid accountId,
        string token,
        string brand,
        string lastFour,
        bool isDefault,
        TimeProvider timeProvider)
    {
        if (accountId == Guid.Empty)
            throw new ArgumentException("A payment method needs an account.", nameof(accountId));

        ArgumentNullException.ThrowIfNull(token);
        ArgumentException.ThrowIfNullOrWhiteSpace(brand);
        ArgumentNullException.ThrowIfNull(lastFour);
        ArgumentNullException.ThrowIfNull(timeProvider);

        if (!token.StartsWith(TokenPrefix, StringComparison.Ordinal))
            throw new BusinessException($"A payment token starts with '{TokenPrefix}'");

        var lastFourIsValid = lastFour.Length == LastFourLength && lastFour.All(char.IsAsciiDigit);
        if (!lastFourIsValid)
            throw new BusinessException($"The last digits of the card must be {LastFourLength.ToString(CultureInfo.InvariantCulture)} digits");

        return new PaymentMethod
        {
            Id = Guid.CreateVersion7(),
            AccountId = accountId,
            Token = token,
            Brand = brand.Trim(),
            LastFour = lastFour,
            IsDefault = isDefault,
            AddedAt = timeProvider.GetUtcNow(),
        };
    }
}
