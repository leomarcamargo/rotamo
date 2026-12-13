namespace Rotamo.Files.API.Requests;

/// <summary>The body of the request for signed read URLs.</summary>
/// <param name="FileIds">The files to read.</param>
public sealed record GetFileUrlsRequest(IReadOnlyList<Guid>? FileIds);
