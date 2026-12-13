using FluentValidation;

namespace Rotamo.Files.Application.Commands.UploadFile;

/// <summary>
/// The input rules of <see cref="UploadFileCommand"/>. The size limit and the format depend on the folder, so the
/// handler checks them.
/// </summary>
public sealed class UploadFileCommandValidator : AbstractValidator<UploadFileCommand>
{
    /// <summary>The longest file name kept.</summary>
    public const int MaximumFileNameLength = 255;

    /// <summary>Declares the rules.</summary>
    public UploadFileCommandValidator()
    {
        RuleFor(command => command.Folder).NotEmpty();
        RuleFor(command => command.OwnerId).NotEmpty();
        RuleFor(command => command.FileName).NotEmpty().MaximumLength(MaximumFileNameLength);
        RuleFor(command => command.Content).NotNull();
        RuleFor(command => command.ClientId).NotEmpty();
    }
}
