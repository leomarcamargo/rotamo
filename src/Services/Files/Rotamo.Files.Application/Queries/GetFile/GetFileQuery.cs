using Mediator;
using Rotamo.Files.Application.Dtos;

namespace Rotamo.Files.Application.Queries.GetFile;

/// <summary>Reads the metadata of a file.</summary>
/// <param name="FileId">The file.</param>
/// <param name="ClientId">The client id of the calling service.</param>
public sealed record GetFileQuery(
    Guid FileId,
    string ClientId) : IRequest<FileDto>;
