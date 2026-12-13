namespace Rotamo.Accounts.Application.Models;

/// <summary>A photo that was written to the storage.</summary>
/// <param name="Version">The version of the photo, which is part of the blob name.</param>
/// <param name="Extension">The file extension, without the dot.</param>
/// <param name="BlobName">The name of the blob inside the photo container.</param>
public sealed record StoredPhoto(
    Guid Version,
    string Extension,
    string BlobName);
