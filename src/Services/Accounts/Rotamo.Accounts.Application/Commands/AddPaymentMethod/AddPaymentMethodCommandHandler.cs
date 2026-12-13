using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Mappings;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Commands.AddPaymentMethod;

/// <summary>Handles <see cref="AddPaymentMethodCommand"/>.</summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="paymentMethodRepository">The payment method repository.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class AddPaymentMethodCommandHandler(
    IAccountRepository accountRepository,
    IPaymentMethodRepository paymentMethodRepository,
    TimeProvider timeProvider)
    : IRequestHandler<AddPaymentMethodCommand, PaymentMethodSummaryDto>
{
    /// <inheritdoc />
    public async ValueTask<PaymentMethodSummaryDto> Handle(
        AddPaymentMethodCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var accountExists = await accountRepository.ExistsAsync(request.AccountId, cancellationToken);
        if (!accountExists)
            throw new EntityNotFoundException(nameof(Account), request.AccountId);

        // The first payment method of an account is its default.
        var hasPaymentMethod = await paymentMethodRepository.AnyAsync(request.AccountId, cancellationToken);
        var paymentMethod = PaymentMethod.Create(
            request.AccountId,
            request.Token,
            request.Brand,
            request.LastFour,
            !hasPaymentMethod,
            timeProvider);

        await paymentMethodRepository.AddAsync(paymentMethod, cancellationToken);

        return paymentMethod.ToSummaryDto();
    }
}
