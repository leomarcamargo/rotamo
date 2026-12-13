namespace Rotamo.Rides.Application.Clients.Accounts.Models;

/// <summary>The status of an account, as the Accounts service answers it.</summary>
/// <param name="AccountId">The account.</param>
/// <param name="Exists">Whether Accounts knows the account.</param>
/// <param name="Status">The status by name, such as <c>Active</c> or <c>Blocked</c>, or <see langword="null"/> when unknown.</param>
internal sealed record AccountStatusResponse(
    Guid AccountId,
    bool Exists,
    string? Status);
