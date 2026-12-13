using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Commands.EnsureAccount;

/// <summary>Returns the account of the caller, creating it from the token on the first access.</summary>
/// <param name="AccountId">The subject of the token.</param>
/// <param name="Name">The display name from the token.</param>
/// <param name="Email">The e-mail address from the token.</param>
public sealed record EnsureAccountCommand(
    Guid AccountId,
    string Name,
    string Email) : IRequest<AccountDto>;
