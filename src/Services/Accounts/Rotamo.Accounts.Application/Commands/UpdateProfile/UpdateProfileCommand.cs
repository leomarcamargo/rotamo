using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Commands.UpdateProfile;

/// <summary>Changes the profile data that the account edits.</summary>
/// <param name="AccountId">The account.</param>
/// <param name="Name">The display name.</param>
/// <param name="PhoneNumber">The phone number, or <see langword="null"/> to remove it.</param>
public sealed record UpdateProfileCommand(
    Guid AccountId,
    string Name,
    string? PhoneNumber) : IRequest<AccountDto>;
