using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Mappings;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Commands.UpdateProfile;

/// <summary>Handles <see cref="UpdateProfileCommand"/>.</summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="accountFileService">Gets the signed URL of the photo.</param>
public sealed class UpdateProfileCommandHandler(
    IAccountRepository accountRepository,
    IAccountFileService accountFileService)
    : IRequestHandler<UpdateProfileCommand, AccountDto>
{
    /// <inheritdoc />
    public async ValueTask<AccountDto> Handle(
        UpdateProfileCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var account = await accountRepository.FindByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Account), request.AccountId);

        account.UpdateProfile(request.Name, request.PhoneNumber);
        await accountRepository.SaveChangesAsync(cancellationToken);

        var photoUrl = await accountFileService.GetUrlAsync(account.PhotoFileId, cancellationToken);
        return account.ToDto(photoUrl);
    }
}
