using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Queries.GetAccountStatus;

/// <summary>Reads whether an account may start rides, for Rides.</summary>
/// <param name="AccountId">The account.</param>
public sealed record GetAccountStatusQuery(Guid AccountId) : IRequest<AccountStatusDto>;
