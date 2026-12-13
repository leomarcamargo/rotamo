using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Mappings;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Commands.RemovePhoto;

/// <summary>Handles <see cref="RemovePhotoCommand"/>.</summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="photoService">Deletes the photo blob.</param>
public sealed class RemovePhotoCommandHandler(
    IAccountRepository accountRepository,
    IPhotoService photoService)
    : IRequestHandler<RemovePhotoCommand, AccountDto>
{
    /// <inheritdoc />
    public async ValueTask<AccountDto> Handle(
        RemovePhotoCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var account = await accountRepository.FindByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Account), request.AccountId);

        var removedBlobName = account.RemovePhoto();
        await accountRepository.SaveChangesAsync(cancellationToken);
        await photoService.DeleteAsync(removedBlobName, cancellationToken);

        return account.ToDto(photoUrl: null);
    }
}
