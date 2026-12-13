using FluentValidation;

namespace Rotamo.Rides.Application.Commands.CancelRide;

/// <summary>The input rules of <see cref="CancelRideCommand"/>.</summary>
public sealed class CancelRideCommandValidator : AbstractValidator<CancelRideCommand>
{
    /// <summary>Declares the rules.</summary>
    public CancelRideCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.AccountId).NotEmpty();
    }
}
