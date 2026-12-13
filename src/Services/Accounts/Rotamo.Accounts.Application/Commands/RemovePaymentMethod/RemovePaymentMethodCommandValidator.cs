using FluentValidation;

namespace Rotamo.Accounts.Application.Commands.RemovePaymentMethod;

/// <summary>The input rules of <see cref="RemovePaymentMethodCommand"/>.</summary>
public sealed class RemovePaymentMethodCommandValidator : AbstractValidator<RemovePaymentMethodCommand>
{
    /// <summary>Declares the rules.</summary>
    public RemovePaymentMethodCommandValidator()
    {
        RuleFor(command => command.AccountId).NotEmpty();
        RuleFor(command => command.PaymentMethodId).NotEmpty();
    }
}
