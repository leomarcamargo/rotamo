using System.Text.Json;
using Rotamo.Accounts.Application.Constants;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Architecture;

/// <summary>
/// The limits of <see cref="UploadLimits"/> repeat the policy of the folders of the Files service, which is the
/// authority. The test reads that policy so the two cannot drift apart without a failing test.
/// </summary>
public sealed class UploadLimitsTests
{
    [Theory]
    [InlineData(FileFolders.ProfilePhotos, UploadLimits.ProfilePhotoBytes)]
    [InlineData(FileFolders.DriverLicenses, UploadLimits.DriverLicenseScanBytes)]
    public void Limit_ShouldMatchTheMaximumOfTheFolderInFiles(
        string folder,
        int limit)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(FilesSettingsPath()));

        var maxBytes = document.RootElement
            .GetProperty("Files")
            .GetProperty("Folders")
            .GetProperty(folder)
            .GetProperty("MaxBytes")
            .GetInt32();

        limit.ShouldBe(maxBytes);
    }

    private static string FilesSettingsPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Rotamo.slnx")))
        {
            directory = directory.Parent;
        }

        directory.ShouldNotBeNull("The repository root (Rotamo.slnx) was not found above the test output.");
        return Path.Combine(directory.FullName, "src", "Services", "Files", "Rotamo.Files.API", "appsettings.json");
    }
}
