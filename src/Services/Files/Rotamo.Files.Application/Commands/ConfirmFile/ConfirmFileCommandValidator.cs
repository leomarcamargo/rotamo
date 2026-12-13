using FluentValidation;

namespace Rotamo.Files.Application.Commands.ConfirmFile;

/// <summary>The input rules of <see cref="ConfirmFileCommand"/>.</summary>
public sealed class ConfirmFileCommandValidator : AbstractValidator<ConfirmFileCommand>
{
    /// <summary>Declares the rules.</summary>
    public ConfirmFileCommandValidator()
    {
        RuleFor(command => command.FileId).NotEmpty();
        RuleFor(command => command.ClientId).NotEmpty();
    }
}
