using System.ComponentModel.DataAnnotations;

namespace Rotamo.Files.Application.Options;

/// <summary>The settings of the Files service.</summary>
public sealed class FilesOptions
{
    /// <summary>The configuration section that binds to this class.</summary>
    public const string SectionName = "Files";

    /// <summary>The folders, by name. The name is also the name of the blob container, so it is lower case.</summary>
    public Dictionary<string, FolderPolicyOptions> Folders { get; init; } = [];

    /// <summary>How long a signed read URL stays valid.</summary>
    [Range(typeof(TimeSpan), "00:00:10", "01:00:00")]
    public TimeSpan UrlValidity { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>How long an upload may wait for its owner to confirm it before the cleanup deletes it.</summary>
    [Range(typeof(TimeSpan), "00:00:10", "7.00:00:00")]
    public TimeSpan PendingLifetime { get; init; } = TimeSpan.FromHours(1);

    /// <summary>
    /// How old a blob without a record must be before the cleanup deletes it as an orphan. It protects an upload that
    /// was stored but whose record is not saved yet.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "7.00:00:00")]
    public TimeSpan OrphanGracePeriod { get; init; } = TimeSpan.FromHours(1);

    /// <summary>How often the cleanup runs.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "7.00:00:00")]
    public TimeSpan CleanupInterval { get; init; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// The address that clients use to reach the Blob service, when it differs from the one the API uses (inside Compose
    /// the API reaches the emulator by its service name). Only the scheme, host and port of a signed URL are replaced.
    /// </summary>
    public Uri? PublicBlobEndpoint { get; init; }
}
