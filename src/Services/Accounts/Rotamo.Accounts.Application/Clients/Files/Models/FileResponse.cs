namespace Rotamo.Accounts.Application.Clients.Files.Models;

/// <summary>What Files answers after it stores a file. Only what Accounts uses is read.</summary>
/// <param name="Id">The file.</param>
/// <param name="Folder">The folder that holds it.</param>
/// <param name="ContentType">The media type that Files detected from the bytes.</param>
/// <param name="Size">The size in bytes.</param>
public sealed record FileResponse(
    Guid Id,
    string Folder,
    string ContentType,
    long Size);
