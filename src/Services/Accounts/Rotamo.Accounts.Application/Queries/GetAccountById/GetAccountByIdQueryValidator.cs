using FluentValidation;

namespace Rotamo.Accounts.Application.Queries.GetAccountById;

/// <summary>The input rules of <see cref="GetAccountByIdQuery"/>.</summary>
public sealed class GetAccountByIdQueryValidator : AbstractValidator<GetAccountByIdQuery>
{
    /// <summary>Declares the rules.</summary>
    public GetAccountByIdQueryValidator()
    {
        RuleFor(query => query.AccountId).NotEmpty();
    }
}
