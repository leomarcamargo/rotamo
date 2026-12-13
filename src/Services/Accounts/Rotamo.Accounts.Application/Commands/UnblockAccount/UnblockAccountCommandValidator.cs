using FluentValidation;

namespace Rotamo.Accounts.Application.Commands.UnblockAccount;

/// <summary>The input rules of <see cref="UnblockAccountCommand"/>.</summary>
public sealed class UnblockAccountCommandValidator : AbstractValidator<UnblockAccountCommand>
{
    /// <summary>Declares the rules.</summary>
    public UnblockAccountCommandValidator()
    {
        RuleFor(command => command.AccountId).NotEmpty();
        RuleFor(command => command.OperatorId).NotEmpty();
    }
}
