using Mediator;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Commands.SetDefaultPaymentMethod;

/// <summary>Handles <see cref="SetDefaultPaymentMethodCommand"/>.</summary>
/// <param name="paymentMethodRepository">The payment method repository.</param>
public sealed class SetDefaultPaymentMethodCommandHandler(IPaymentMethodRepository paymentMethodRepository)
    : IRequestHandler<SetDefaultPaymentMethodCommand>
{
    /// <inheritdoc />
    public async ValueTask<Unit> Handle(
        SetDefaultPaymentMethodCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var found = await paymentMethodRepository.SetDefaultAsync(
            request.AccountId,
            request.PaymentMethodId,
            cancellationToken);

        if (!found)
            throw new EntityNotFoundException(nameof(PaymentMethod), request.PaymentMethodId);

        return Unit.Value;
    }
}
