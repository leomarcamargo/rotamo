using FluentValidation;

namespace Rotamo.Files.Application.Commands.DeleteFile;

/// <summary>The input rules of <see cref="DeleteFileCommand"/>.</summary>
public sealed class DeleteFileCommandValidator : AbstractValidator<DeleteFileCommand>
{
    /// <summary>Declares the rules.</summary>
    public DeleteFileCommandValidator()
    {
        RuleFor(command => command.FileId).NotEmpty();
        RuleFor(command => command.ClientId).NotEmpty();
    }
}
