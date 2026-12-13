using Rotamo.Accounts.Domain.Enums;

namespace Rotamo.Accounts.Application.Dtos;

/// <summary>An account as returned by the use cases.</summary>
/// <param name="Id">The identifier, which is the subject of the token.</param>
/// <param name="Name">The display name.</param>
/// <param name="Email">The e-mail address.</param>
/// <param name="PhoneNumber">The phone number, when given.</param>
/// <param name="Status">Whether the account may start rides.</param>
/// <param name="DriverLicense">The driver licence, once completed.</param>
/// <param name="PhotoUrl">A short-lived signed URL of the profile photo, while the account has one.</param>
/// <param name="CreatedAt">When the account was created.</param>
public sealed record AccountDto(
    Guid Id,
    string Name,
    string Email,
    string? PhoneNumber,
    AccountStatus Status,
    DriverLicenseDto? DriverLicense,
    Uri? PhotoUrl,
    DateTimeOffset CreatedAt);
