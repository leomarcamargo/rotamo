using FluentValidation;
using Rotamo.Accounts.Application.Models;

namespace Rotamo.Accounts.Application.Services.Abstractions;

/// <summary>Stores, removes and exposes the profile photos.</summary>
public interface IPhotoService
{
    /// <summary>Checks the content of a photo and stores it as a new version.</summary>
    /// <param name="accountId">The account that owns the photo.</param>
    /// <param name="content">The photo content, positioned at its start.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The stored photo.</returns>
    /// <exception cref="ValidationException">The content is not a JPEG, PNG or WebP image.</exception>
    Task<StoredPhoto> StoreAsync(
        Guid accountId,
        Stream content,
        CancellationToken cancellationToken);

    /// <summary>Deletes a photo blob. A failure is logged and not thrown: a blob left behind is an orphan, and the cleanup removes it.</summary>
    /// <param name="blobName">The blob name, or <see langword="null"/> when there is nothing to delete.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes when the delete was tried.</returns>
    Task DeleteAsync(
        string? blobName,
        CancellationToken cancellationToken);

    /// <summary>Creates the short-lived signed URL that lets the caller read a photo.</summary>
    /// <param name="blobName">The blob name, or <see langword="null"/> when the account has no photo.</param>
    /// <returns>The URL, or <see langword="null"/> when there is no photo.</returns>
    Uri? CreateUrl(string? blobName);
}
