using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Mappings;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Queries.ListPaymentMethods;

/// <summary>Handles <see cref="ListPaymentMethodsQuery"/>.</summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="paymentMethodRepository">The payment method repository.</param>
public sealed class ListPaymentMethodsQueryHandler(
    IAccountRepository accountRepository,
    IPaymentMethodRepository paymentMethodRepository)
    : IRequestHandler<ListPaymentMethodsQuery, IReadOnlyList<PaymentMethodSummaryDto>>
{
    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<PaymentMethodSummaryDto>> Handle(
        ListPaymentMethodsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var accountExists = await accountRepository.ExistsAsync(request.AccountId, cancellationToken);
        if (!accountExists)
            throw new EntityNotFoundException(nameof(Account), request.AccountId);

        var paymentMethods = await paymentMethodRepository.ListByAccountAsync(request.AccountId, cancellationToken);

        return [.. paymentMethods.Select(paymentMethod => paymentMethod.ToSummaryDto())];
    }
}
