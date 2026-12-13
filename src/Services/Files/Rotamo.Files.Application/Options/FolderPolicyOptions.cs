namespace Rotamo.Files.Application.Options;

/// <summary>The policy of one folder: what it accepts and which services may write to it.</summary>
public sealed class FolderPolicyOptions
{
    /// <summary>The largest file size that any folder can ever be configured with. The API limits the request body to it.</summary>
    public const int MaximumAllowedBytes = 10 * 1024 * 1024;

    /// <summary>The formats the folder accepts, by name (<c>jpeg</c>, <c>png</c>, <c>webp</c>, <c>pdf</c>).</summary>
    public string[] Formats { get; init; } = [];

    /// <summary>The largest file accepted, in bytes.</summary>
    public int MaxBytes { get; init; } = MaximumAllowedBytes;

    /// <summary>The client ids of the services that may write, read and delete in the folder.</summary>
    public string[] Writers { get; init; } = [];
}
