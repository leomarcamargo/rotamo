namespace Rotamo.Files.Application.Models;

/// <summary>A file format that the service recognizes by its first bytes.</summary>
/// <param name="Name">The name used in the folder policies, such as <c>jpeg</c>.</param>
/// <param name="Extension">The extension of the stored blob, without the dot.</param>
/// <param name="ContentType">The media type.</param>
public sealed record FileFormat(
    string Name,
    string Extension,
    string ContentType);
