using Mediator;
using Rotamo.Files.Application.Dtos;

namespace Rotamo.Files.Application.Commands.UploadFile;

/// <summary>Stores a file in a folder. The file is pending until its owner confirms it.</summary>
/// <param name="Folder">The folder.</param>
/// <param name="OwnerId">The owner of the file.</param>
/// <param name="FileName">The name the uploader gave the file.</param>
/// <param name="Content">The content, positioned at its start and seekable.</param>
/// <param name="ClientId">The client id of the calling service.</param>
public sealed record UploadFileCommand(
    string Folder,
    Guid OwnerId,
    string FileName,
    Stream Content,
    string ClientId) : IRequest<FileDto>;
