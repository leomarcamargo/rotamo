using FluentValidation;

namespace Rotamo.Accounts.Application.Commands.BlockAccount;

/// <summary>The input rules of <see cref="BlockAccountCommand"/>.</summary>
public sealed class BlockAccountCommandValidator : AbstractValidator<BlockAccountCommand>
{
    /// <summary>Declares the rules.</summary>
    public BlockAccountCommandValidator()
    {
        RuleFor(command => command.AccountId).NotEmpty();
        RuleFor(command => command.OperatorId).NotEmpty();
        RuleFor(command => command.Reason).NotEmpty().MaximumLength(500);
    }
}
