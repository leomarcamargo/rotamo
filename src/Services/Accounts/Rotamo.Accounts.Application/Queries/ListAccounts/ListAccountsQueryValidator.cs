using FluentValidation;

namespace Rotamo.Accounts.Application.Queries.ListAccounts;

/// <summary>The input rules of <see cref="ListAccountsQuery"/>.</summary>
public sealed class ListAccountsQueryValidator : AbstractValidator<ListAccountsQuery>
{
    private const int MaximumPageSize = 100;

    /// <summary>Declares the rules.</summary>
    public ListAccountsQueryValidator()
    {
        RuleFor(query => query.Status).IsInEnum();

        // The upper limit keeps the number of skipped rows within an int.
        RuleFor(query => query.Page).InclusiveBetween(1, int.MaxValue / MaximumPageSize);
        RuleFor(query => query.PageSize).InclusiveBetween(1, MaximumPageSize);
    }
}
