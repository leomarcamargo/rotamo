using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Commands.UnblockAccount;

/// <summary>Lifts the block of an account.</summary>
/// <param name="AccountId">The account to unblock.</param>
public sealed record UnblockAccountCommand(Guid AccountId) : IRequest<AccountDto>;
