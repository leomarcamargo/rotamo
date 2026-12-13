using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Queries.GetAccountContact;

/// <summary>Reads how to reach an account, for the services that notify it.</summary>
/// <param name="AccountId">The account.</param>
public sealed record GetAccountContactQuery(Guid AccountId) : IRequest<ContactDto>;
