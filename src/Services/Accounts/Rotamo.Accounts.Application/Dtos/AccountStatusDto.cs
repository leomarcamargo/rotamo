using Rotamo.Accounts.Domain.Enums;

namespace Rotamo.Accounts.Application.Dtos;

/// <summary>Whether an account may start rides, as read by Rides.</summary>
/// <param name="AccountId">The account.</param>
/// <param name="Status">The status of the account.</param>
public sealed record AccountStatusDto(
    Guid AccountId,
    AccountStatus Status);
