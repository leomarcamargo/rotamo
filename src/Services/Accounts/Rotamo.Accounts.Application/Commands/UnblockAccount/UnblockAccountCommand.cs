using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Commands.UnblockAccount;

/// <summary>Lifts the block of an account.</summary>
/// <param name="AccountId">The account to unblock.</param>
/// <param name="OperatorId">The operator who lifts the block, which is the subject of the token.</param>
public sealed record UnblockAccountCommand(
    Guid AccountId,
    Guid OperatorId) : IRequest<AccountDto>;
