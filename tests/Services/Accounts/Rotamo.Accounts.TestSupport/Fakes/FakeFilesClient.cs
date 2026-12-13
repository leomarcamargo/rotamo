using FluentValidation;
using FluentValidation.Results;
using Rotamo.Accounts.Application.Clients.Files;
using Rotamo.Accounts.Application.Clients.Files.Models;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.TestSupport.Fakes;

/// <summary>
/// The Files service in memory. It accepts a JPEG, a PNG, a WebP or a PDF by the first bytes, as the real one does, and
/// can be made to fail, as when Files is down.
/// </summary>
public sealed class FakeFilesClient : IFilesClient
{
    private readonly object _lock = new();
    private readonly List<FakeStoredFile> _files = [];

    /// <summary>Gets or sets whether every call fails as if the Files service did not answer.</summary>
    public bool IsUnavailable { get; set; }

    /// <summary>Gets or sets whether only the confirmation fails.</summary>
    public bool ConfirmFails { get; set; }

    /// <summary>Gets or sets whether only the deletion of one file fails, as when Files fails on a single call.</summary>
    public bool DeleteFails { get; set; }

    /// <summary>Gets or sets whether the URLs are refused with 403, as when the realm lacks a scope.</summary>
    public bool RefusesToken { get; set; }

    /// <summary>Gets a copy of the files that are stored now.</summary>
    public IReadOnlyList<FakeStoredFile> Files
    {
        get
        {
            lock (_lock)
                return [.. _files];
        }
    }

    /// <summary>Gets the files of an owner in a folder.</summary>
    /// <param name="ownerId">The owner.</param>
    /// <param name="folder">The folder.</param>
    /// <returns>The files, none when there are none.</returns>
    public IReadOnlyList<FakeStoredFile> FilesOf(
        Guid ownerId,
        string folder) =>
        [.. Files.Where(file => file.OwnerId == ownerId && file.Folder == folder)];

    /// <inheritdoc />
    public async Task<FileResponse> UploadAsync(
        string folder,
        Guid ownerId,
        string fileName,
        Stream content,
        CancellationToken cancellationToken)
    {
        ThrowWhenUnavailable();

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();

        if (!StartsLikeAnAcceptedFile(bytes))
            throw new ValidationException([new ValidationFailure("file", "The file must be a JPEG, PNG, WebP or PDF")]);

        var stored = new FakeStoredFile(Guid.CreateVersion7(), folder, ownerId, fileName, bytes);

        lock (_lock)
            _files.Add(stored);

        return new FileResponse(stored.Id, folder, "application/octet-stream", bytes.Length);
    }

    /// <inheritdoc />
    public Task ConfirmAsync(
        Guid fileId,
        CancellationToken cancellationToken)
    {
        ThrowWhenUnavailable();

        if (ConfirmFails)
            throw new DependencyUnavailableException("Files answered 500 when Accounts confirmed a file");

        lock (_lock)
        {
            var file = _files.FirstOrDefault(candidate => candidate.Id == fileId)
                ?? throw new DependencyUnavailableException("Files answered 404 when Accounts confirmed a file");

            file.Confirmed = true;
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task DeleteAsync(
        Guid fileId,
        CancellationToken cancellationToken)
    {
        ThrowWhenUnavailable();

        if (DeleteFails)
            throw new DependencyUnavailableException("Files answered 500 when Accounts deleted a file");

        lock (_lock)
            _files.RemoveAll(file => file.Id == fileId);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task DeleteByOwnerAsync(
        Guid ownerId,
        string folder,
        CancellationToken cancellationToken)
    {
        ThrowWhenUnavailable();

        lock (_lock)
            _files.RemoveAll(file => file.OwnerId == ownerId && file.Folder == folder);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<IReadOnlyDictionary<Guid, Uri>> GetUrlsAsync(
        IReadOnlyCollection<Guid> fileIds,
        CancellationToken cancellationToken)
    {
        ThrowWhenUnavailable();

        if (RefusesToken)
            throw new HttpRequestException("Files refused the token of Accounts (403)", inner: null, System.Net.HttpStatusCode.Forbidden);

        lock (_lock)
        {
            IReadOnlyDictionary<Guid, Uri> urls = _files
                .Where(file => fileIds.Contains(file.Id))
                .ToDictionary(file => file.Id, file => new Uri($"https://files.test/{file.Folder}/{file.Id}?sig=test"));

            return Task.FromResult(urls);
        }
    }

    private void ThrowWhenUnavailable()
    {
        if (IsUnavailable)
            throw new DependencyUnavailableException("The Files service did not answer. Try again shortly");
    }

    private static bool StartsLikeAnAcceptedFile(byte[] bytes) =>
        StartsWith(bytes, [0xFF, 0xD8, 0xFF]) ||
        StartsWith(bytes, [0x89, 0x50, 0x4E, 0x47]) ||
        StartsWith(bytes, "%PDF"u8.ToArray()) ||
        (StartsWith(bytes, "RIFF"u8.ToArray()) && bytes.Length >= 12 && bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8));

    private static bool StartsWith(
        byte[] bytes,
        byte[] prefix) =>
        bytes.AsSpan().StartsWith(prefix);
}
