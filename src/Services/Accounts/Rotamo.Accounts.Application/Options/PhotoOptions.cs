using System.ComponentModel.DataAnnotations;

namespace Rotamo.Accounts.Application.Options;

/// <summary>The settings of the profile photos.</summary>
public sealed class PhotoOptions
{
    /// <summary>The configuration section that binds to this class.</summary>
    public const string SectionName = "Photos";

    /// <summary>The blob container of the profile photos.</summary>
    [Required]
    public string Container { get; init; } = "profile-photos";

    /// <summary>The largest photo size that can ever be configured. The API limits the whole request body to it.</summary>
    public const int MaximumAllowedBytes = 2 * 1024 * 1024;

    /// <summary>The largest photo accepted, in bytes.</summary>
    [Range(1, MaximumAllowedBytes)]
    public int MaxBytes { get; init; } = MaximumAllowedBytes;

    /// <summary>How long the signed URL of a photo stays valid.</summary>
    [Range(typeof(TimeSpan), "00:00:10", "01:00:00")]
    public TimeSpan UrlValidity { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// How old a blob must be before the cleanup may delete it as an orphan. It protects an upload that was stored
    /// but whose account update has not finished yet.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "7.00:00:00")]
    public TimeSpan OrphanGracePeriod { get; init; } = TimeSpan.FromHours(1);

    /// <summary>
    /// The address that clients use to reach the Blob service, when it differs from the one the API uses (inside Compose
    /// the API reaches the emulator by its service name). Only the scheme, host and port of a signed URL are replaced.
    /// </summary>
    public Uri? PublicBlobEndpoint { get; init; }

    /// <summary>How often the orphan cleanup runs.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "7.00:00:00")]
    public TimeSpan CleanupInterval { get; init; } = TimeSpan.FromHours(6);
}
