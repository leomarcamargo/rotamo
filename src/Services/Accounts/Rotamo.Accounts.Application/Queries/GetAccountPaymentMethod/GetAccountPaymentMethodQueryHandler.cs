using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Queries.GetAccountPaymentMethod;

/// <summary>Handles <see cref="GetAccountPaymentMethodQuery"/>.</summary>
/// <param name="paymentMethodRepository">The payment method repository.</param>
public sealed class GetAccountPaymentMethodQueryHandler(IPaymentMethodRepository paymentMethodRepository)
    : IRequestHandler<GetAccountPaymentMethodQuery, PaymentMethodDto>
{
    /// <inheritdoc />
    public async ValueTask<PaymentMethodDto> Handle(
        GetAccountPaymentMethodQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        // An account that does not exist has no payment method either, so both cases are a 404.
        var paymentMethod = await paymentMethodRepository.GetDefaultAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(PaymentMethod), request.AccountId);

        return new PaymentMethodDto(paymentMethod.AccountId, paymentMethod.Token, paymentMethod.Brand, paymentMethod.LastFour);
    }
}
