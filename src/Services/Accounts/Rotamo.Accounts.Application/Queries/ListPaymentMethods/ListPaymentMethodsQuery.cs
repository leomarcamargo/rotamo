using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Queries.ListPaymentMethods;

/// <summary>Lists the payment methods of an account, the default first.</summary>
/// <param name="AccountId">The account.</param>
public sealed record ListPaymentMethodsQuery(Guid AccountId) : IRequest<IReadOnlyList<PaymentMethodSummaryDto>>;
