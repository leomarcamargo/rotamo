using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Options;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Files.Application.Models;
using Rotamo.Files.Application.Options;
using Rotamo.Files.Application.Services.Abstractions;

namespace Rotamo.Files.Application.Services;

/// <summary>The <see cref="IFolderPolicyService"/> over the folders of <see cref="FilesOptions"/>.</summary>
/// <param name="filesOptions">The settings, which hold the folders.</param>
public sealed class FolderPolicyService(IOptions<FilesOptions> filesOptions) : IFolderPolicyService
{
    private readonly Dictionary<string, FolderPolicyOptions> _folders = filesOptions.Value.Folders;

    /// <inheritdoc />
    public FolderPolicy GetForUpload(
        string folder,
        string clientId)
    {
        var exists = _folders.TryGetValue(folder, out var policy);

        if (!exists)
            throw new ValidationException([new ValidationFailure("folder", "The folder does not exist")]);

        var isWriter = policy!.Writers.Contains(clientId);

        if (!isWriter)
            throw new ForbiddenException($"The client may not write to the folder '{folder}'");

        // The names were checked when the service started, so every one resolves.
        var formats = policy.Formats
            .Select(name => FileFormatDetector.FindByName(name)!)
            .ToList();

        return new FolderPolicy(folder, formats, policy.MaxBytes);
    }

    /// <inheritdoc />
    public void EnsureCanManage(
        string folder,
        string clientId)
    {
        var canManage = CanManage(folder, clientId);

        if (!canManage)
            throw new ForbiddenException($"The client may not use the folder '{folder}'");
    }

    /// <inheritdoc />
    public bool CanManage(
        string folder,
        string clientId) =>
        _folders.TryGetValue(folder, out var policy) && policy.Writers.Contains(clientId);

    /// <inheritdoc />
    public IReadOnlyCollection<string> ListFolders() => _folders.Keys;
}
