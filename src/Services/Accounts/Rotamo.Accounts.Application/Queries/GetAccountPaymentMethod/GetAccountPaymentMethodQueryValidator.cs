using FluentValidation;

namespace Rotamo.Accounts.Application.Queries.GetAccountPaymentMethod;

/// <summary>The input rules of <see cref="GetAccountPaymentMethodQuery"/>.</summary>
public sealed class GetAccountPaymentMethodQueryValidator : AbstractValidator<GetAccountPaymentMethodQuery>
{
    /// <summary>Declares the rules.</summary>
    public GetAccountPaymentMethodQueryValidator()
    {
        RuleFor(query => query.AccountId).NotEmpty();
    }
}
