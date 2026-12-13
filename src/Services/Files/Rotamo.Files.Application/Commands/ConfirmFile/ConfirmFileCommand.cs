using Mediator;
using Rotamo.Files.Application.Dtos;

namespace Rotamo.Files.Application.Commands.ConfirmFile;

/// <summary>Keeps a pending file: its owner confirms that something now points at it.</summary>
/// <param name="FileId">The file.</param>
/// <param name="ClientId">The client id of the calling service.</param>
public sealed record ConfirmFileCommand(
    Guid FileId,
    string ClientId) : IRequest<FileDto>;
