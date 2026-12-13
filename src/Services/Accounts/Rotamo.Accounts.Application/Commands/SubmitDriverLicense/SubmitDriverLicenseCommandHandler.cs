using Mediator;
using Rotamo.Accounts.Application.Clients.Files;
using Rotamo.Accounts.Application.Constants;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Mappings;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Commands.SubmitDriverLicense;

/// <summary>
/// Handles <see cref="SubmitDriverLicenseCommand"/>. A scan goes to Files first and is confirmed before the document
/// points at it, and it is deleted again if the document cannot be saved. The new document replaces the current one,
/// which is kept as history. A licence that is not acceptable is refused before anything is saved.
/// </summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="documentRepository">The document repository.</param>
/// <param name="filesClient">The client of the Files service.</param>
/// <param name="accountFileService">Gets the URL of the scan and deletes it when the document is not saved.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class SubmitDriverLicenseCommandHandler(
    IAccountRepository accountRepository,
    IDocumentRepository documentRepository,
    IFilesClient filesClient,
    IAccountFileService accountFileService,
    TimeProvider timeProvider)
    : IRequestHandler<SubmitDriverLicenseCommand, DocumentDto>
{
    /// <inheritdoc />
    public async ValueTask<DocumentDto> Handle(
        SubmitDriverLicenseCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var accountExists = await accountRepository.ExistsAsync(request.AccountId, cancellationToken);
        if (!accountExists)
            throw new EntityNotFoundException(nameof(Account), request.AccountId);

        // A licence that will be refused never sends its scan to Files.
        Document.EnsureDriverLicenseIsAcceptable(request.Number, request.Category, request.ExpiresOn, timeProvider);

        var scanFileId = await UploadScanAsync(request, cancellationToken);

        Document document;

        try
        {
            if (scanFileId is not null)
                await filesClient.ConfirmAsync(scanFileId.Value, cancellationToken);

            document = Document.SubmitDriverLicense(
                request.AccountId,
                request.Number,
                request.Category,
                request.ExpiresOn,
                scanFileId,
                timeProvider);

            await documentRepository.AddAsync(document, cancellationToken);
        }
        catch
        {
            await accountFileService.TryDeleteAsync(scanFileId, CancellationToken.None);
            throw;
        }

        var scanUrl = await accountFileService.GetUrlAsync(scanFileId, cancellationToken);
        return document.ToDto(scanUrl);
    }

    private async Task<Guid?> UploadScanAsync(
        SubmitDriverLicenseCommand request,
        CancellationToken cancellationToken)
    {
        if (request.Scan is null)
            return null;

        var file = await filesClient.UploadAsync(
            FileFolders.DriverLicenses,
            request.AccountId,
            request.ScanFileName!,
            request.Scan,
            cancellationToken);

        return file.Id;
    }
}
