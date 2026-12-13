using FluentValidation;

namespace Rotamo.Accounts.Application.Commands.DeleteAccount;

/// <summary>The input rules of <see cref="DeleteAccountCommand"/>.</summary>
public sealed class DeleteAccountCommandValidator : AbstractValidator<DeleteAccountCommand>
{
    /// <summary>Declares the rules.</summary>
    public DeleteAccountCommandValidator()
    {
        RuleFor(command => command.AccountId).NotEmpty();
    }
}
