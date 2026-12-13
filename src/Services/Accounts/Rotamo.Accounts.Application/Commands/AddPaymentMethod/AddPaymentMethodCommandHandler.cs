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

        var current = await paymentMethodRepository.ListByAccountAsync(request.AccountId, cancellationToken);

        if (current.Count >= PaymentMethod.MaximumPerAccount)
            throw new BusinessException($"An account may hold at most {PaymentMethod.MaximumPerAccount} payment methods");

        var alreadyAdded = current.Any(paymentMethod => paymentMethod.Token == request.Token);
        if (alreadyAdded)
            throw new BusinessException("The payment method was already added to the account");

        // The first payment method of an account is its default. The repository checks again after the insert, in case
        // a removal ran at the same time.
        var paymentMethod = PaymentMethod.Create(
            request.AccountId,
            request.Token,
            request.Brand,
            request.LastFour,
            current.Count == 0,
            timeProvider);

        await paymentMethodRepository.AddAsync(paymentMethod, cancellationToken);

        return paymentMethod.ToSummaryDto();
    }
}
