using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Queries.GetAccountById;

/// <summary>Reads one account, for an operator.</summary>
/// <param name="AccountId">The account.</param>
public sealed record GetAccountByIdQuery(Guid AccountId) : IRequest<AccountDto>;
