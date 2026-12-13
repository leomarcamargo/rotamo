using FluentValidation;

namespace Rotamo.Accounts.Application.Queries.ListDocuments;

/// <summary>The input rules of <see cref="ListDocumentsQuery"/>.</summary>
public sealed class ListDocumentsQueryValidator : AbstractValidator<ListDocumentsQuery>
{
    /// <summary>Declares the rules.</summary>
    public ListDocumentsQueryValidator() => RuleFor(query => query.AccountId).NotEmpty();
}
