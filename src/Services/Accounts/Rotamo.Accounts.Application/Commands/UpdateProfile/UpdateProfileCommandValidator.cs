using FluentValidation;

namespace Rotamo.Accounts.Application.Commands.UpdateProfile;

/// <summary>The input rules of <see cref="UpdateProfileCommand"/>.</summary>
public sealed class UpdateProfileCommandValidator : AbstractValidator<UpdateProfileCommand>
{
    private const string PhonePattern = @"^\+?[0-9 ()-]{8,30}$";

    /// <summary>Declares the rules.</summary>
    public UpdateProfileCommandValidator()
    {
        RuleFor(command => command.AccountId).NotEmpty();
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.PhoneNumber)
            .Matches(PhonePattern)
            .WithMessage("The phone number may have digits, spaces, parentheses and hyphens, with 8 to 30 characters")
            .When(command => !string.IsNullOrWhiteSpace(command.PhoneNumber));
    }
}
