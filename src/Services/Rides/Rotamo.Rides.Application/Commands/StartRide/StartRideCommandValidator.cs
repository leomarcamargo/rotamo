using FluentValidation;

namespace Rotamo.Rides.Application.Commands.StartRide;

/// <summary>The input rules of <see cref="StartRideCommand"/>.</summary>
public sealed class StartRideCommandValidator : AbstractValidator<StartRideCommand>
{
    /// <summary>Declares the rules.</summary>
    public StartRideCommandValidator()
    {
        RuleFor(command => command.VehicleId).NotEmpty();
        RuleFor(command => command.AccountId).NotEmpty();
    }
}
