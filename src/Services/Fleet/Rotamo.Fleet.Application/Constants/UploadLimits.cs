namespace Rotamo.Fleet.Application.Constants;

/// <summary>
/// The size limit Fleet checks before it sends a file. It repeats the policy of the folder in the Files service, which
/// stays the authority; the check here only refuses an oversized request early.
/// </summary>
public static class UploadLimits
{
    /// <summary>The largest vehicle photo, in bytes.</summary>
    public const int VehiclePhotoBytes = 2 * 1024 * 1024;
}
