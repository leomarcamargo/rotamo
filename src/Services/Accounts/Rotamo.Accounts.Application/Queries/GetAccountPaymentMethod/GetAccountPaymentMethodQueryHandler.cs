using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Queries.GetAccountPaymentMethod;

/// <summary>Handles <see cref="GetAccountPaymentMethodQuery"/>.</summary>
/// <param name="accountRepository">The account repository.</param>
public sealed class GetAccountPaymentMethodQueryHandler(IAccountRepository accountRepository)
    : IRequestHandler<GetAccountPaymentMethodQuery, PaymentMethodDto>
{
    /// <inheritdoc />
    public async ValueTask<PaymentMethodDto> Handle(
        GetAccountPaymentMethodQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var account = await accountRepository.GetByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Account), request.AccountId);

        var paymentMethod = account.PaymentMethod
            ?? throw new EntityNotFoundException("Payment method", request.AccountId);

        return new PaymentMethodDto(account.Id, paymentMethod.Token, paymentMethod.Brand, paymentMethod.LastFour);
    }
}
