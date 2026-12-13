using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Mappings;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Commands.CompleteDriverLicense;

/// <summary>Handles <see cref="CompleteDriverLicenseCommand"/>.</summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="photoService">Creates the signed URL of the photo.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class CompleteDriverLicenseCommandHandler(
    IAccountRepository accountRepository,
    IPhotoService photoService,
    TimeProvider timeProvider)
    : IRequestHandler<CompleteDriverLicenseCommand, AccountDto>
{
    /// <inheritdoc />
    public async ValueTask<AccountDto> Handle(
        CompleteDriverLicenseCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var account = await accountRepository.FindByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Account), request.AccountId);

        account.CompleteDriverLicense(request.Number, request.Category, request.ExpiresOn, timeProvider);
        await accountRepository.SaveChangesAsync(cancellationToken);

        return account.ToDto(photoService.CreateUrl(account.PhotoBlobName));
    }
}
