using Rotamo.Files.Application.Options;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;

namespace Rotamo.Files.TestSupport.Options;

/// <summary>The settings that the tests of Files use, with the folders and the clients of the real configuration.</summary>
public static class TestFilesOptions
{
    /// <summary>The client that writes the profile photos and the driver licences.</summary>
    public const string AccountsClient = "rotamo-accounts";

    /// <summary>A client that may write one folder of its own and none of the others.</summary>
    public const string FleetClient = ClientIds.Fleet;

    /// <summary>The folder of the profile photos.</summary>
    public const string ProfilePhotos = "profile-photos";

    /// <summary>The folder of the driver licences.</summary>
    public const string DriverLicenses = "driver-licenses";

    /// <summary>The folder that only Fleet may write.</summary>
    public const string VehicleImages = "vehicle-images";

    /// <summary>Creates the settings.</summary>
    /// <returns>The settings, with a pending lifetime of one hour.</returns>
    public static FilesOptions Create() =>
        new()
        {
            Folders = new Dictionary<string, FolderPolicyOptions>
            {
                [ProfilePhotos] = new()
                {
                    Formats = ["jpeg", "png", "webp"],
                    MaxBytes = 2 * 1024 * 1024,
                    Writers = [AccountsClient],
                },
                [DriverLicenses] = new()
                {
                    Formats = ["jpeg", "png", "webp", "pdf"],
                    MaxBytes = 5 * 1024 * 1024,
                    Writers = [AccountsClient],
                },
                [VehicleImages] = new()
                {
                    Formats = ["jpeg", "png"],
                    MaxBytes = 1024 * 1024,
                    Writers = [FleetClient],
                },
            },
            PendingLifetime = TimeSpan.FromHours(1),
            OrphanGracePeriod = TimeSpan.FromHours(1),
        };
}
