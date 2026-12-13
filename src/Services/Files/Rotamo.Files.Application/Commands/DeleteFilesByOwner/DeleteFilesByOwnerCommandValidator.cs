using FluentValidation;

namespace Rotamo.Files.Application.Commands.DeleteFilesByOwner;

/// <summary>The input rules of <see cref="DeleteFilesByOwnerCommand"/>.</summary>
public sealed class DeleteFilesByOwnerCommandValidator : AbstractValidator<DeleteFilesByOwnerCommand>
{
    /// <summary>Declares the rules.</summary>
    public DeleteFilesByOwnerCommandValidator()
    {
        RuleFor(command => command.OwnerId).NotEmpty();
        RuleFor(command => command.Folder).NotEmpty();
        RuleFor(command => command.ClientId).NotEmpty();
    }
}
