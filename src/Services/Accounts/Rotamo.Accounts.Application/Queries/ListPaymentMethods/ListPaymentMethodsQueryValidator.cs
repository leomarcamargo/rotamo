using FluentValidation;

namespace Rotamo.Accounts.Application.Queries.ListPaymentMethods;

/// <summary>The input rules of <see cref="ListPaymentMethodsQuery"/>.</summary>
public sealed class ListPaymentMethodsQueryValidator : AbstractValidator<ListPaymentMethodsQuery>
{
    /// <summary>Declares the rules.</summary>
    public ListPaymentMethodsQueryValidator()
    {
        RuleFor(query => query.AccountId).NotEmpty();
    }
}
