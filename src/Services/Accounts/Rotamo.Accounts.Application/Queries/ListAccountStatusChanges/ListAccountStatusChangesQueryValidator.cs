using FluentValidation;

namespace Rotamo.Accounts.Application.Queries.ListAccountStatusChanges;

/// <summary>The input rules of <see cref="ListAccountStatusChangesQuery"/>.</summary>
public sealed class ListAccountStatusChangesQueryValidator : AbstractValidator<ListAccountStatusChangesQuery>
{
    private const int MaximumPageSize = 100;

    /// <summary>Declares the rules.</summary>
    public ListAccountStatusChangesQueryValidator()
    {
        RuleFor(query => query.AccountId).NotEmpty();

        // The upper limit keeps the number of skipped rows within an int.
        RuleFor(query => query.Page).InclusiveBetween(1, int.MaxValue / MaximumPageSize);
        RuleFor(query => query.PageSize).InclusiveBetween(1, MaximumPageSize);
    }
}
