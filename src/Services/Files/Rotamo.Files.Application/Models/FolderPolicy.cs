namespace Rotamo.Files.Application.Models;

/// <summary>The policy of a folder after its settings were resolved.</summary>
/// <param name="Folder">The folder name.</param>
/// <param name="Formats">The formats the folder accepts.</param>
/// <param name="MaxBytes">The largest file accepted, in bytes.</param>
public sealed record FolderPolicy(
    string Folder,
    IReadOnlyList<FileFormat> Formats,
    int MaxBytes);
