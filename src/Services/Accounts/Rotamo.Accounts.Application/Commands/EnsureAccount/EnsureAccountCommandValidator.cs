using FluentValidation;

namespace Rotamo.Accounts.Application.Commands.EnsureAccount;

/// <summary>The input rules of <see cref="EnsureAccountCommand"/>.</summary>
public sealed class EnsureAccountCommandValidator : AbstractValidator<EnsureAccountCommand>
{
    /// <summary>Declares the rules.</summary>
    public EnsureAccountCommandValidator()
    {
        RuleFor(command => command.AccountId).NotEmpty();
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Email).NotEmpty().EmailAddress().MaximumLength(320);
    }
}
