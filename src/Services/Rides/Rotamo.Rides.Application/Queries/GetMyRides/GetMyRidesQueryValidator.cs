using FluentValidation;

namespace Rotamo.Rides.Application.Queries.GetMyRides;

/// <summary>The input rules of <see cref="GetMyRidesQuery"/>.</summary>
public sealed class GetMyRidesQueryValidator : AbstractValidator<GetMyRidesQuery>
{
    private const int MaximumPageSize = 100;

    /// <summary>Declares the rules.</summary>
    public GetMyRidesQueryValidator()
    {
        RuleFor(query => query.AccountId).NotEmpty();
        RuleFor(query => query.Status).IsInEnum();

        // The upper limit keeps the number of skipped rows within an int.
        RuleFor(query => query.Page).InclusiveBetween(1, int.MaxValue / MaximumPageSize);
        RuleFor(query => query.PageSize).InclusiveBetween(1, MaximumPageSize);
    }
}
