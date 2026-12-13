using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Commands.BlockAccount;

/// <summary>Blocks an account, so it cannot start rides.</summary>
/// <param name="AccountId">The account to block.</param>
/// <param name="OperatorId">The operator who blocks it, which is the subject of the token.</param>
/// <param name="Reason">Why the account is blocked.</param>
public sealed record BlockAccountCommand(
    Guid AccountId,
    Guid OperatorId,
    string Reason) : IRequest<AccountDto>;
