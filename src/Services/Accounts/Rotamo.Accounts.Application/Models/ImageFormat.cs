namespace Rotamo.Accounts.Application.Models;

/// <summary>An image format that a profile photo may have.</summary>
/// <param name="Extension">The file extension, without the dot.</param>
/// <param name="ContentType">The media type.</param>
public sealed record ImageFormat(
    string Extension,
    string ContentType);
