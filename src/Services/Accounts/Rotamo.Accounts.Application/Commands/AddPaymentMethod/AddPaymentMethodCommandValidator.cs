using FluentValidation;

namespace Rotamo.Accounts.Application.Commands.AddPaymentMethod;

/// <summary>The input rules of <see cref="AddPaymentMethodCommand"/>.</summary>
public sealed class AddPaymentMethodCommandValidator : AbstractValidator<AddPaymentMethodCommand>
{
    /// <summary>Declares the rules.</summary>
    public AddPaymentMethodCommandValidator()
    {
        RuleFor(command => command.AccountId).NotEmpty();
        RuleFor(command => command.Token).NotEmpty().MaximumLength(100);
        RuleFor(command => command.Brand).NotEmpty().MaximumLength(30);
        RuleFor(command => command.LastFour).NotEmpty().MaximumLength(4);
    }
}
