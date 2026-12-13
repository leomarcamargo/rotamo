using FluentValidation;

namespace Rotamo.Rides.Application.Queries.GetRideById;

/// <summary>The input rules of <see cref="GetRideByIdQuery"/>.</summary>
public sealed class GetRideByIdQueryValidator : AbstractValidator<GetRideByIdQuery>
{
    /// <summary>Declares the rules.</summary>
    public GetRideByIdQueryValidator()
    {
        RuleFor(query => query.Id).NotEmpty();
        RuleFor(query => query.AccountId).NotEmpty();
    }
}
