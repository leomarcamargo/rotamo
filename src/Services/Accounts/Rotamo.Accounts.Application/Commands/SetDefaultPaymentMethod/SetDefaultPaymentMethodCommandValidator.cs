using FluentValidation;

namespace Rotamo.Accounts.Application.Commands.SetDefaultPaymentMethod;

/// <summary>The input rules of <see cref="SetDefaultPaymentMethodCommand"/>.</summary>
public sealed class SetDefaultPaymentMethodCommandValidator : AbstractValidator<SetDefaultPaymentMethodCommand>
{
    /// <summary>Declares the rules.</summary>
    public SetDefaultPaymentMethodCommandValidator()
    {
        RuleFor(command => command.AccountId).NotEmpty();
        RuleFor(command => command.PaymentMethodId).NotEmpty();
    }
}
