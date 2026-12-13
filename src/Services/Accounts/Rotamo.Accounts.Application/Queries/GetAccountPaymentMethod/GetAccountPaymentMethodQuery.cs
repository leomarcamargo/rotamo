using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Queries.GetAccountPaymentMethod;

/// <summary>Reads the default payment method of an account, for the services that charge it.</summary>
/// <param name="AccountId">The account.</param>
public sealed record GetAccountPaymentMethodQuery(Guid AccountId) : IRequest<PaymentMethodDto>;
