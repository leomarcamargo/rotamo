using System.Security.Cryptography;
using FluentValidation;
using FluentValidation.Results;
using Mediator;
using Microsoft.Extensions.Options;
using Rotamo.Files.Application.Dtos;
using Rotamo.Files.Application.Mappings;
using Rotamo.Files.Application.Models;
using Rotamo.Files.Application.Options;
using Rotamo.Files.Application.Services;
using Rotamo.Files.Application.Services.Abstractions;
using Rotamo.Files.Domain.Abstractions;
using Rotamo.Files.Domain.Entities;

namespace Rotamo.Files.Application.Commands.UploadFile;

/// <summary>
/// Handles <see cref="UploadFileCommand"/>. The blob is written first and the record afterwards. If the record cannot
/// be saved the blob is deleted, and if even that fails the cleanup removes it as an orphan.
/// </summary>
/// <param name="folderPolicyService">Resolves the policy of the folder.</param>
/// <param name="fileBlobService">Stores the blob.</param>
/// <param name="storedFileRepository">The file repository.</param>
/// <param name="filesOptions">The settings.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class UploadFileCommandHandler(
    IFolderPolicyService folderPolicyService,
    IFileBlobService fileBlobService,
    IStoredFileRepository storedFileRepository,
    IOptions<FilesOptions> filesOptions,
    TimeProvider timeProvider)
    : IRequestHandler<UploadFileCommand, FileDto>
{
    /// <inheritdoc />
    public async ValueTask<FileDto> Handle(
        UploadFileCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var policy = folderPolicyService.GetForUpload(request.Folder, request.ClientId);
        var content = request.Content;

        if (content.Length == 0)
            throw Invalid("The file is empty");

        if (content.Length > policy.MaxBytes)
            throw Invalid($"The file must be at most {policy.MaxBytes} bytes");

        var format = await DetectAsync(content, policy, cancellationToken);

        // The hash is computed over the whole stream, which is then rewound for the upload.
        var hash = await SHA256.HashDataAsync(content, cancellationToken);
        var sha256 = Convert.ToHexStringLower(hash);
        content.Seek(0, SeekOrigin.Begin);

        var fileName = NameOf(request.FileName);
        var now = timeProvider.GetUtcNow();
        var pendingLifetime = filesOptions.Value.PendingLifetime;

        var storedFile = StoredFile.Upload(
            request.Folder,
            fileName,
            format.ContentType,
            format.Extension,
            content.Length,
            sha256,
            request.OwnerId,
            request.ClientId,
            now,
            pendingLifetime);

        await fileBlobService.UploadAsync(
            storedFile.Folder,
            storedFile.BlobName,
            content,
            storedFile.ContentType,
            cancellationToken);

        try
        {
            await storedFileRepository.AddAsync(storedFile, cancellationToken);
        }
        catch
        {
            await DeleteBlobQuietlyAsync(storedFile);
            throw;
        }

        return storedFile.ToDto();
    }

    private static async Task<FileFormat> DetectAsync(
        Stream content,
        FolderPolicy policy,
        CancellationToken cancellationToken)
    {
        var header = new byte[FileFormatDetector.HeaderLength];
        var read = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        var format = FileFormatDetector.Detect(header.AsSpan(0, read));

        var isAccepted = format is not null && policy.Formats.Any(accepted => accepted.Name == format.Name);

        if (!isAccepted)
        {
            var names = string.Join(", ", policy.Formats.Select(accepted => accepted.Name.ToUpperInvariant()));
            throw Invalid($"The file must be one of these formats: {names}");
        }

        // The header was read from the stream, so the hash starts again from the beginning.
        content.Seek(0, SeekOrigin.Begin);

        return format!;
    }

    // Only the last part of a path is kept, whichever separator the client used.
    private static string NameOf(string fileName)
    {
        var separator = fileName.LastIndexOfAny(['/', '\\']);
        var name = fileName[(separator + 1)..].Trim();

        return string.IsNullOrEmpty(name) ? "file" : name;
    }

    private async Task DeleteBlobQuietlyAsync(StoredFile storedFile)
    {
        try
        {
            await fileBlobService.DeleteAsync(storedFile.Folder, storedFile.BlobName, CancellationToken.None);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The cleanup removes a blob that has no record.
        }
    }

    private static ValidationException Invalid(string message) =>
        new([new ValidationFailure("file", message)]);
}
