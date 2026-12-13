namespace Rotamo.Accounts.Application.Constants;

/// <summary>
/// The size limits Accounts checks before it sends a file. They repeat the policy of the folders of the Files service,
/// which stays the authority; the check here only refuses an oversized request early.
/// </summary>
public static class UploadLimits
{
    /// <summary>The largest profile photo, in bytes.</summary>
    public const int ProfilePhotoBytes = 2 * 1024 * 1024;

    /// <summary>The largest scan of a driver licence, in bytes.</summary>
    public const int DriverLicenseScanBytes = 5 * 1024 * 1024;
}
