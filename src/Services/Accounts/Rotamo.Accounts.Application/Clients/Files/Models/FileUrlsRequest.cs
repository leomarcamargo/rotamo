namespace Rotamo.Accounts.Application.Clients.Files.Models;

/// <summary>The body of the request for signed read URLs.</summary>
/// <param name="FileIds">The files to read.</param>
public sealed record FileUrlsRequest(IReadOnlyList<Guid> FileIds);
