using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Domain.Entities;

namespace Rotamo.Accounts.Application.Mappings;

/// <summary>Maps accounts to what the use cases return.</summary>
internal static class AccountMappingExtensions
{
    private const int VisibleLicenseDigits = 3;

    /// <summary>Maps an account.</summary>
    /// <param name="account">The account.</param>
    /// <param name="photoUrl">The signed URL of the photo, or <see langword="null"/> when there is none.</param>
    /// <returns>The DTO.</returns>
    public static AccountDto ToDto(
        this Account account,
        Uri? photoUrl)
    {
        var license = account.DriverLicense is null
            ? null
            : new DriverLicenseDto(
                MaskNumber(account.DriverLicense.Number),
                account.DriverLicense.Category,
                account.DriverLicense.ExpiresOn,
                account.DriverLicense.VerifiedAt);

        var paymentMethod = account.PaymentMethod is null
            ? null
            : new PaymentMethodSummaryDto(
                account.PaymentMethod.Brand,
                account.PaymentMethod.LastFour,
                account.PaymentMethod.AddedAt);

        return new AccountDto(
            account.Id,
            account.Name,
            account.Email,
            account.PhoneNumber,
            account.Status,
            account.BlockReason,
            account.BlockedAt,
            license,
            paymentMethod,
            photoUrl,
            account.CreatedAt);
    }

    private static string MaskNumber(string number) =>
        string.Concat(new string('*', number.Length - VisibleLicenseDigits), number.AsSpan(number.Length - VisibleLicenseDigits));
}
