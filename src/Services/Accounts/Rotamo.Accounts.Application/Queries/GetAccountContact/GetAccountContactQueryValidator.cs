using FluentValidation;

namespace Rotamo.Accounts.Application.Queries.GetAccountContact;

/// <summary>The input rules of <see cref="GetAccountContactQuery"/>.</summary>
public sealed class GetAccountContactQueryValidator : AbstractValidator<GetAccountContactQuery>
{
    /// <summary>Declares the rules.</summary>
    public GetAccountContactQueryValidator()
    {
        RuleFor(query => query.AccountId).NotEmpty();
    }
}
