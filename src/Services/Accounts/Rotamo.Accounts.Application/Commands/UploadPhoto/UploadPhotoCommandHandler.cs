using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Mappings;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Commands.UploadPhoto;

/// <summary>
/// Handles <see cref="UploadPhotoCommand"/>. The blob is written first and the account is updated afterwards. If the
/// update fails the new blob is deleted, and if even that fails the orphan cleanup removes it.
/// </summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="photoService">Stores and deletes the photo blobs.</param>
public sealed class UploadPhotoCommandHandler(
    IAccountRepository accountRepository,
    IPhotoService photoService)
    : IRequestHandler<UploadPhotoCommand, AccountDto>
{
    /// <inheritdoc />
    public async ValueTask<AccountDto> Handle(
        UploadPhotoCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var account = await accountRepository.FindByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Account), request.AccountId);

        var stored = await photoService.StoreAsync(account.Id, request.Content, cancellationToken);

        string? previousBlobName;

        try
        {
            previousBlobName = account.ReplacePhoto(stored.Version, stored.Extension);
            await accountRepository.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await photoService.DeleteAsync(stored.BlobName, CancellationToken.None);
            throw;
        }

        await photoService.DeleteAsync(previousBlobName, cancellationToken);

        return account.ToDto(photoService.CreateUrl(stored.BlobName));
    }
}
