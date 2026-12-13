using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Queries.ListDocuments;

/// <summary>Lists the documents of an account, the current ones and the history.</summary>
/// <param name="AccountId">The account.</param>
public sealed record ListDocumentsQuery(Guid AccountId) : IRequest<IReadOnlyList<DocumentDto>>;
