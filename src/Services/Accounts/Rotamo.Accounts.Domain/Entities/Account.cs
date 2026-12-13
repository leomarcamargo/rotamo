using System.Globalization;
using Rotamo.Accounts.Domain.Enums;
using Rotamo.Accounts.Domain.ValueObjects;
using Rotamo.Domain.Core.Abstractions;
using Rotamo.Domain.Core.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Domain.Entities;

/// <summary>The profile of a person who uses Rotamo, owned by the Accounts service.</summary>
public sealed class Account : AuditableEntity, IVersioned
{
    private const int LicenseNumberLength = 11;
    private const int LastFourLength = 4;
    private const string PaymentTokenPrefix = "tok_";

    private static readonly string[] _licenseCategories = ["A", "B", "C", "D", "E", "AB", "AC", "AD", "AE"];

    // Used by Entity Framework.
    private Account()
    {
    }

    /// <summary>The identifier. It is the <c>sub</c> claim of the token, so the account and its login are the same.</summary>
    public Guid Id { get; private set; }

    /// <summary>The display name.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>The e-mail address.</summary>
    public string Email { get; private set; } = string.Empty;

    /// <summary>The phone number, when given.</summary>
    public string? PhoneNumber { get; private set; }

    /// <summary>Whether the account may start rides.</summary>
    public AccountStatus Status { get; private set; }

    /// <summary>When an operator blocked the account, while it is blocked.</summary>
    public DateTimeOffset? BlockedAt { get; private set; }

    /// <summary>Why an operator blocked the account, while it is blocked.</summary>
    public string? BlockReason { get; private set; }

    /// <summary>The driver licence, once completed.</summary>
    public DriverLicense? DriverLicense { get; private set; }

    /// <summary>The payment method, once set.</summary>
    public PaymentMethod? PaymentMethod { get; private set; }

    /// <summary>The version of the profile photo, while the account has one.</summary>
    public Guid? PhotoVersion { get; private set; }

    /// <summary>The file extension of the profile photo (<c>jpg</c>, <c>png</c> or <c>webp</c>), while it has one.</summary>
    public string? PhotoExtension { get; private set; }

    /// <inheritdoc />
    public byte[] RowVersion { get; private set; } = [];

    /// <summary>The name of the blob that holds the profile photo, while the account has one.</summary>
    public string? PhotoBlobName =>
        PhotoVersion is null || PhotoExtension is null ? null : BlobNameOf(Id, PhotoVersion.Value, PhotoExtension);

    /// <summary>Gets the name of a profile photo blob, inside the photo container.</summary>
    /// <param name="accountId">The account that owns the photo.</param>
    /// <param name="version">The version of the photo.</param>
    /// <param name="extension">The file extension, without the dot.</param>
    /// <returns>The blob name, <c>{accountId}/{version}.{extension}</c>.</returns>
    public static string BlobNameOf(
        Guid accountId,
        Guid version,
        string extension) =>
        $"{accountId}/{version}.{extension}";

    /// <summary>Creates the profile of an account the first time it is seen.</summary>
    /// <param name="id">The account identifier, which is the subject of the token.</param>
    /// <param name="name">The display name, from the token.</param>
    /// <param name="email">The e-mail address, from the token.</param>
    /// <returns>The new account, active and without licence, payment method or photo.</returns>
    public static Account Register(
        Guid id,
        string name,
        string email)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("An account needs an identifier.", nameof(id));

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        return new Account
        {
            Id = id,
            Name = name.Trim(),
            Email = email.Trim(),
            Status = AccountStatus.Active,
        };
    }

    /// <summary>Takes the e-mail address that the identity provider now reports for the account.</summary>
    /// <param name="email">The e-mail address from the token.</param>
    public void ChangeEmail(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        Email = email.Trim();
    }

    /// <summary>
    /// Checks that the account may be deleted. A blocked account may not: deleting it would let the person open a new
    /// account, with no block, with the same login.
    /// </summary>
    /// <exception cref="BusinessException">The account is blocked.</exception>
    public void EnsureCanBeDeleted()
    {
        if (Status == AccountStatus.Blocked)
            throw new BusinessException($"Account '{Id}' is blocked and cannot be deleted");
    }

    /// <summary>Changes the profile data the person edits.</summary>
    /// <param name="name">The display name.</param>
    /// <param name="phoneNumber">The phone number, or <see langword="null"/> to remove it.</param>
    public void UpdateProfile(
        string name,
        string? phoneNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Name = name.Trim();
        PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
    }

    /// <summary>
    /// Completes the driver licence. The check is simulated: it only validates the shape and the date. A licence is
    /// valid through the whole day it expires, counted in the local time zone of the clock.
    /// </summary>
    /// <param name="number">The licence number, 11 digits.</param>
    /// <param name="category">The licence category.</param>
    /// <param name="expiresOn">The last day the licence is valid.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <exception cref="BusinessException">The number, the category or the date is not acceptable.</exception>
    public void CompleteDriverLicense(
        string number,
        string category,
        DateOnly expiresOn,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(number);
        ArgumentNullException.ThrowIfNull(category);
        ArgumentNullException.ThrowIfNull(timeProvider);

        var now = timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var normalizedCategory = category.Trim().ToUpperInvariant();

        var numberIsValid = number.Length == LicenseNumberLength && number.All(char.IsAsciiDigit);
        if (!numberIsValid)
            throw new BusinessException($"The driver licence number must have {LicenseNumberLength.ToString(CultureInfo.InvariantCulture)} digits");

        if (!_licenseCategories.Contains(normalizedCategory))
            throw new BusinessException($"The driver licence category must be one of {string.Join(", ", _licenseCategories)}");

        if (expiresOn < today)
            throw new BusinessException("The driver licence is expired");

        DriverLicense = new DriverLicense(number, normalizedCategory, expiresOn, now);
    }

    /// <summary>Sets the payment method from a token that a gateway issued.</summary>
    /// <param name="token">The payment token, which starts with <c>tok_</c>.</param>
    /// <param name="brand">The card brand.</param>
    /// <param name="lastFour">The last four digits of the card.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <exception cref="BusinessException">The token or the last digits are not acceptable.</exception>
    public void SetPaymentMethod(
        string token,
        string brand,
        string lastFour,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(token);
        ArgumentException.ThrowIfNullOrWhiteSpace(brand);
        ArgumentNullException.ThrowIfNull(lastFour);
        ArgumentNullException.ThrowIfNull(timeProvider);

        if (!token.StartsWith(PaymentTokenPrefix, StringComparison.Ordinal))
            throw new BusinessException($"A payment token starts with '{PaymentTokenPrefix}'");

        var lastFourIsValid = lastFour.Length == LastFourLength && lastFour.All(char.IsAsciiDigit);
        if (!lastFourIsValid)
            throw new BusinessException($"The last digits of the card must be {LastFourLength.ToString(CultureInfo.InvariantCulture)} digits");

        PaymentMethod = new PaymentMethod(token, brand.Trim(), lastFour, timeProvider.GetUtcNow());
    }

    /// <summary>Blocks the account, so it cannot start rides.</summary>
    /// <param name="reason">Why the account is blocked.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <exception cref="BusinessException">The account is already blocked.</exception>
    public void Block(
        string reason,
        TimeProvider timeProvider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentNullException.ThrowIfNull(timeProvider);

        if (Status == AccountStatus.Blocked)
            throw new BusinessException($"Account '{Id}' is already blocked");

        Status = AccountStatus.Blocked;
        BlockReason = reason.Trim();
        BlockedAt = timeProvider.GetUtcNow();
    }

    /// <summary>Lifts the block, so the account may start rides again.</summary>
    /// <exception cref="BusinessException">The account is not blocked.</exception>
    public void Unblock()
    {
        if (Status != AccountStatus.Blocked)
            throw new BusinessException($"Account '{Id}' is not blocked");

        Status = AccountStatus.Active;
        BlockReason = null;
        BlockedAt = null;
    }

    /// <summary>Points the account at a new profile photo.</summary>
    /// <param name="version">The version of the new photo.</param>
    /// <param name="extension">The file extension of the new photo, without the dot.</param>
    /// <returns>The blob name of the photo that was replaced, or <see langword="null"/> when there was none.</returns>
    public string? ReplacePhoto(
        Guid version,
        string extension)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extension);

        if (version == Guid.Empty)
            throw new ArgumentException("A photo needs a version.", nameof(version));

        var previous = PhotoBlobName;
        PhotoVersion = version;
        PhotoExtension = extension;
        return previous;
    }

    /// <summary>Removes the profile photo reference.</summary>
    /// <returns>The blob name of the photo that was removed, or <see langword="null"/> when there was none.</returns>
    public string? RemovePhoto()
    {
        var previous = PhotoBlobName;
        PhotoVersion = null;
        PhotoExtension = null;
        return previous;
    }
}
