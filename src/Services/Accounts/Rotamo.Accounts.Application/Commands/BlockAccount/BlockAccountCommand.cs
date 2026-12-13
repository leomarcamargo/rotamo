using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Commands.BlockAccount;

/// <summary>Blocks an account, so it cannot start rides.</summary>
/// <param name="AccountId">The account to block.</param>
/// <param name="Reason">Why the account is blocked.</param>
public sealed record BlockAccountCommand(
    Guid AccountId,
    string Reason) : IRequest<AccountDto>;
