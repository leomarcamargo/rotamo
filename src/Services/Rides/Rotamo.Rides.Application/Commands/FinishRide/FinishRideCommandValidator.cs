using FluentValidation;

namespace Rotamo.Rides.Application.Commands.FinishRide;

/// <summary>The input rules of <see cref="FinishRideCommand"/>.</summary>
public sealed class FinishRideCommandValidator : AbstractValidator<FinishRideCommand>
{
    /// <summary>Declares the rules.</summary>
    public FinishRideCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.AccountId).NotEmpty();
    }
}
