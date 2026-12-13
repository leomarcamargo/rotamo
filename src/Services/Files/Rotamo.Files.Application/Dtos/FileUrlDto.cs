namespace Rotamo.Files.Application.Dtos;

/// <summary>A short-lived signed URL to read one file.</summary>
/// <param name="Id">The file.</param>
/// <param name="Url">The signed URL.</param>
/// <param name="ExpiresAt">When the URL stops working.</param>
public sealed record FileUrlDto(
    Guid Id,
    Uri Url,
    DateTimeOffset ExpiresAt);
