using Mediator;
using Rotamo.Files.Application.Dtos;

namespace Rotamo.Files.Application.Queries.GetFileUrls;

/// <summary>Creates signed read URLs for several files at once.</summary>
/// <param name="FileIds">The files.</param>
/// <param name="ClientId">The client id of the calling service.</param>
public sealed record GetFileUrlsQuery(
    IReadOnlyList<Guid> FileIds,
    string ClientId) : IRequest<IReadOnlyList<FileUrlDto>>;
