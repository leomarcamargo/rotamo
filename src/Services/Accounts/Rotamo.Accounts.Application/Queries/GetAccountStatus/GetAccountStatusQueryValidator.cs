using FluentValidation;

namespace Rotamo.Accounts.Application.Queries.GetAccountStatus;

/// <summary>The input rules of <see cref="GetAccountStatusQuery"/>.</summary>
public sealed class GetAccountStatusQueryValidator : AbstractValidator<GetAccountStatusQuery>
{
    /// <summary>Declares the rules.</summary>
    public GetAccountStatusQueryValidator()
    {
        RuleFor(query => query.AccountId).NotEmpty();
    }
}
