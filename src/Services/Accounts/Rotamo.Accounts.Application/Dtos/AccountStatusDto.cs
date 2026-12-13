using Rotamo.Accounts.Domain.Enums;

namespace Rotamo.Accounts.Application.Dtos;

/// <summary>Whether an account may start rides, as read by Rides.</summary>
/// <param name="AccountId">The account.</param>
/// <param name="Exists">
/// Whether Accounts knows the account. An account that never opened its profile is unknown, and nothing blocks it.
/// </param>
/// <param name="Status">The status of the account, or <see langword="null"/> when it is unknown.</param>
public sealed record AccountStatusDto(
    Guid AccountId,
    bool Exists,
    AccountStatus? Status);
