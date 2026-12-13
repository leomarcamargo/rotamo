namespace Rotamo.Accounts.Application.Dtos;

/// <summary>How to reach an account, as read by the services that notify it.</summary>
/// <param name="AccountId">The account.</param>
/// <param name="Name">The display name.</param>
/// <param name="Email">The e-mail address.</param>
/// <param name="PhoneNumber">The phone number, when the account gave one.</param>
public sealed record ContactDto(
    Guid AccountId,
    string Name,
    string Email,
    string? PhoneNumber);
