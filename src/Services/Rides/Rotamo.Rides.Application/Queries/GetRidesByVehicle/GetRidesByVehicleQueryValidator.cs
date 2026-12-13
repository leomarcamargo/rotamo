using FluentValidation;

namespace Rotamo.Rides.Application.Queries.GetRidesByVehicle;

/// <summary>The input rules of <see cref="GetRidesByVehicleQuery"/>.</summary>
public sealed class GetRidesByVehicleQueryValidator : AbstractValidator<GetRidesByVehicleQuery>
{
    /// <summary>Declares the rules.</summary>
    public GetRidesByVehicleQueryValidator()
    {
        RuleFor(query => query.VehicleId).NotEmpty();
        RuleFor(query => query.AccountId).NotEmpty();
    }
}
