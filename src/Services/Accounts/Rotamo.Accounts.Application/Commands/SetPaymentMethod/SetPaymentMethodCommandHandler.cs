using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Mappings;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Commands.SetPaymentMethod;

/// <summary>Handles <see cref="SetPaymentMethodCommand"/>.</summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="photoService">Creates the signed URL of the photo.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class SetPaymentMethodCommandHandler(
    IAccountRepository accountRepository,
    IPhotoService photoService,
    TimeProvider timeProvider)
    : IRequestHandler<SetPaymentMethodCommand, AccountDto>
{
    /// <inheritdoc />
    public async ValueTask<AccountDto> Handle(
        SetPaymentMethodCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var account = await accountRepository.FindByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Account), request.AccountId);

        account.SetPaymentMethod(request.Token, request.Brand, request.LastFour, timeProvider);
        await accountRepository.SaveChangesAsync(cancellationToken);

        return account.ToDto(photoService.CreateUrl(account.PhotoBlobName));
    }
}
