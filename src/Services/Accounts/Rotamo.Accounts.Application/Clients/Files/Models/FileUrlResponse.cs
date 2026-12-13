namespace Rotamo.Accounts.Application.Clients.Files.Models;

/// <summary>A short-lived signed URL to read one file.</summary>
/// <param name="Id">The file.</param>
/// <param name="Url">The signed URL.</param>
/// <param name="ExpiresAt">When the URL stops working.</param>
public sealed record FileUrlResponse(
    Guid Id,
    Uri Url,
    DateTimeOffset ExpiresAt);
