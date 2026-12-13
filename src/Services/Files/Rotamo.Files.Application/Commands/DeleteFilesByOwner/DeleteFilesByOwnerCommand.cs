using Mediator;

namespace Rotamo.Files.Application.Commands.DeleteFilesByOwner;

/// <summary>Deletes every file of an owner in a folder, which is what the deletion of an account needs.</summary>
/// <param name="OwnerId">The owner.</param>
/// <param name="Folder">The folder.</param>
/// <param name="ClientId">The client id of the calling service.</param>
public sealed record DeleteFilesByOwnerCommand(
    Guid OwnerId,
    string Folder,
    string ClientId) : IRequest;
