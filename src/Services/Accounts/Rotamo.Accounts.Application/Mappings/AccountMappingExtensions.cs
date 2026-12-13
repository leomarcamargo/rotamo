using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Domain.Entities;

namespace Rotamo.Accounts.Application.Mappings;

/// <summary>Maps accounts to what the use cases return.</summary>
internal static class AccountMappingExtensions
{
    /// <summary>Maps an account.</summary>
    /// <param name="account">The account.</param>
    /// <param name="photoUrl">The signed URL of the photo, or <see langword="null"/> when there is none.</param>
    /// <returns>The DTO.</returns>
    public static AccountDto ToDto(
        this Account account,
        Uri? photoUrl)
    {
        return new AccountDto(
            account.Id,
            account.Name,
            account.Email,
            account.PhoneNumber,
            account.Status,
            photoUrl,
            account.CreatedAt);
    }
}
