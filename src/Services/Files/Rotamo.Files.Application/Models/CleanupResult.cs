namespace Rotamo.Files.Application.Models;

/// <summary>What one run of the cleanup removed.</summary>
/// <param name="ExpiredFiles">The pending files that were never confirmed.</param>
/// <param name="OrphanBlobs">The blobs that had no record.</param>
public sealed record CleanupResult(
    int ExpiredFiles,
    int OrphanBlobs);
