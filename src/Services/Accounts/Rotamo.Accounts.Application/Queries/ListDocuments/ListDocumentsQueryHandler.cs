using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Mappings;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Queries.ListDocuments;

/// <summary>Handles <see cref="ListDocumentsQuery"/>.</summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="documentRepository">The document repository.</param>
/// <param name="accountFileService">Gets the signed URLs of the scans in one call.</param>
public sealed class ListDocumentsQueryHandler(
    IAccountRepository accountRepository,
    IDocumentRepository documentRepository,
    IAccountFileService accountFileService)
    : IRequestHandler<ListDocumentsQuery, IReadOnlyList<DocumentDto>>
{
    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<DocumentDto>> Handle(
        ListDocumentsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var accountExists = await accountRepository.ExistsAsync(request.AccountId, cancellationToken);
        if (!accountExists)
            throw new EntityNotFoundException(nameof(Account), request.AccountId);

        var documents = await documentRepository.ListByAccountAsync(request.AccountId, cancellationToken);
        var scanUrls = await accountFileService.GetUrlsAsync(
            documents.Select(document => document.FileId),
            cancellationToken);

        return [.. documents.Select(document => document.ToDto(ScanUrlOf(document, scanUrls)))];
    }

    private static Uri? ScanUrlOf(
        Document document,
        IReadOnlyDictionary<Guid, Uri> scanUrls) =>
        document.FileId is null ? null : scanUrls.GetValueOrDefault(document.FileId.Value);
}
