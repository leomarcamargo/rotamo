using FluentValidation;

namespace Rotamo.Accounts.Application.Commands.SetPaymentMethod;

/// <summary>The input rules of <see cref="SetPaymentMethodCommand"/>.</summary>
public sealed class SetPaymentMethodCommandValidator : AbstractValidator<SetPaymentMethodCommand>
{
    /// <summary>Declares the rules.</summary>
    public SetPaymentMethodCommandValidator()
    {
        RuleFor(command => command.AccountId).NotEmpty();
        RuleFor(command => command.Token).NotEmpty().MaximumLength(100);
        RuleFor(command => command.Brand).NotEmpty().MaximumLength(30);
        RuleFor(command => command.LastFour).NotEmpty().MaximumLength(4);
    }
}
