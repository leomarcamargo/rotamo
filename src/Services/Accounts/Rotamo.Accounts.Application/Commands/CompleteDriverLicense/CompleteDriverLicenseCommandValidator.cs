using FluentValidation;

namespace Rotamo.Accounts.Application.Commands.CompleteDriverLicense;

/// <summary>The input rules of <see cref="CompleteDriverLicenseCommand"/>.</summary>
public sealed class CompleteDriverLicenseCommandValidator : AbstractValidator<CompleteDriverLicenseCommand>
{
    /// <summary>Declares the rules.</summary>
    public CompleteDriverLicenseCommandValidator()
    {
        RuleFor(command => command.AccountId).NotEmpty();
        RuleFor(command => command.Number).NotEmpty().MaximumLength(30);
        RuleFor(command => command.Category).NotEmpty().MaximumLength(10);
    }
}
