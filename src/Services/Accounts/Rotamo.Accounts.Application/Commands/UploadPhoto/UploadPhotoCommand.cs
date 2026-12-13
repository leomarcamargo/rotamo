using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Commands.UploadPhoto;

/// <summary>Replaces the profile photo of an account.</summary>
/// <param name="AccountId">The account.</param>
/// <param name="Content">The photo content, positioned at its start and seekable.</param>
/// <param name="Length">The size of the content in bytes.</param>
public sealed record UploadPhotoCommand(
    Guid AccountId,
    Stream Content,
    long Length) : IRequest<AccountDto>;
