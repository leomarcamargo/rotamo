using FluentValidation;
using Microsoft.Extensions.Options;
using Rotamo.Accounts.Application.Options;

namespace Rotamo.Accounts.Application.Commands.UploadPhoto;

/// <summary>The input rules of <see cref="UploadPhotoCommand"/>. What the bytes are is checked when the photo is stored.</summary>
public sealed class UploadPhotoCommandValidator : AbstractValidator<UploadPhotoCommand>
{
    /// <summary>Declares the rules.</summary>
    /// <param name="photoOptions">The photo settings, which hold the size limit.</param>
    public UploadPhotoCommandValidator(IOptions<PhotoOptions> photoOptions)
    {
        ArgumentNullException.ThrowIfNull(photoOptions);

        var maxBytes = photoOptions.Value.MaxBytes;

        RuleFor(command => command.AccountId).NotEmpty();
        RuleFor(command => command.Content).NotNull();
        RuleFor(command => command.Length)
            .GreaterThan(0).WithMessage("The photo is empty")
            .LessThanOrEqualTo(maxBytes).WithMessage($"The photo must be at most {maxBytes} bytes");
    }
}
