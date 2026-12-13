using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Commands.RemovePhoto;

/// <summary>Removes the profile photo of an account.</summary>
/// <param name="AccountId">The account.</param>
public sealed record RemovePhotoCommand(Guid AccountId) : IRequest<AccountDto>;
