using Rotamo.Domain.Core.Exceptions;
using Rotamo.Files.Application.Models;

namespace Rotamo.Files.Application.Services.Abstractions;

/// <summary>Answers what a folder accepts and which client may use it.</summary>
public interface IFolderPolicyService
{
    /// <summary>Gets the policy of a folder for an upload, after checking that the client may write to it.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="clientId">The client id of the caller.</param>
    /// <returns>The policy.</returns>
    /// <exception cref="FluentValidation.ValidationException">The folder does not exist.</exception>
    /// <exception cref="ForbiddenException">The client may not write to the folder.</exception>
    FolderPolicy GetForUpload(
        string folder,
        string clientId);

    /// <summary>Checks that a client may read, confirm and delete files of a folder, which is what it may write.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="clientId">The client id of the caller.</param>
    /// <exception cref="ForbiddenException">The client may not use the folder, or the folder is no longer configured.</exception>
    void EnsureCanManage(
        string folder,
        string clientId);

    /// <summary>Tells whether a client may manage the files of a folder.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="clientId">The client id of the caller.</param>
    /// <returns><see langword="true"/> when the client may.</returns>
    bool CanManage(
        string folder,
        string clientId);

    /// <summary>Lists the configured folders.</summary>
    /// <returns>The folder names.</returns>
    IReadOnlyCollection<string> ListFolders();
}
