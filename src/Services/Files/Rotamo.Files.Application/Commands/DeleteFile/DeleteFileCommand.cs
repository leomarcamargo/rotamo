using Mediator;

namespace Rotamo.Files.Application.Commands.DeleteFile;

/// <summary>Deletes a file and its blob. Deleting a file that is already deleted changes nothing.</summary>
/// <param name="FileId">The file.</param>
/// <param name="ClientId">The client id of the calling service.</param>
public sealed record DeleteFileCommand(
    Guid FileId,
    string ClientId) : IRequest;
