using FluentValidation;

namespace Rotamo.Accounts.Application.Commands.RemovePhoto;

/// <summary>The input rules of <see cref="RemovePhotoCommand"/>.</summary>
public sealed class RemovePhotoCommandValidator : AbstractValidator<RemovePhotoCommand>
{
    /// <summary>Declares the rules.</summary>
    public RemovePhotoCommandValidator()
    {
        RuleFor(command => command.AccountId).NotEmpty();
    }
}
