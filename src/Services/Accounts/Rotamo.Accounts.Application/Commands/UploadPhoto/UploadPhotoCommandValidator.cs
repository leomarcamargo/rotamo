using FluentValidation;
using Rotamo.Accounts.Application.Constants;

namespace Rotamo.Accounts.Application.Commands.UploadPhoto;

/// <summary>The input rules of <see cref="UploadPhotoCommand"/>. What the bytes are is checked by the Files service.</summary>
public sealed class UploadPhotoCommandValidator : AbstractValidator<UploadPhotoCommand>
{
    /// <summary>Declares the rules.</summary>
    public UploadPhotoCommandValidator()
    {
        RuleFor(command => command.AccountId).NotEmpty();
        RuleFor(command => command.Content).NotNull();
        RuleFor(command => command.FileName).NotEmpty().MaximumLength(255);
        RuleFor(command => command.Length)
            .GreaterThan(0).WithMessage("The photo is empty")
            .LessThanOrEqualTo(UploadLimits.ProfilePhotoBytes).WithMessage($"The photo must be at most {UploadLimits.ProfilePhotoBytes} bytes");
    }
}
