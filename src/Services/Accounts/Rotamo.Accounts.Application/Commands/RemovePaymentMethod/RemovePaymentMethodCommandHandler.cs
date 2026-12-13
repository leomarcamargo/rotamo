using Mediator;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Commands.RemovePaymentMethod;

/// <summary>Handles <see cref="RemovePaymentMethodCommand"/>.</summary>
/// <param name="paymentMethodRepository">The payment method repository.</param>
public sealed class RemovePaymentMethodCommandHandler(IPaymentMethodRepository paymentMethodRepository)
    : IRequestHandler<RemovePaymentMethodCommand>
{
    /// <inheritdoc />
    public async ValueTask<Unit> Handle(
        RemovePaymentMethodCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var found = await paymentMethodRepository.RemoveAsync(
            request.AccountId,
            request.PaymentMethodId,
            cancellationToken);

        if (!found)
            throw new EntityNotFoundException(nameof(PaymentMethod), request.PaymentMethodId);

        return Unit.Value;
    }
}
