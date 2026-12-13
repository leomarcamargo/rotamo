using Rotamo.Files.Application.Options;
using Rotamo.Files.TestSupport.Options;
using Shouldly;

namespace Rotamo.Files.UnitTests.Options;

public sealed class FilesOptionsValidatorTests
{
    private readonly FilesOptionsValidator _filesOptionsValidator = new();

    [Fact]
    public void Validate_WhenTheFoldersAreCorrect_ShouldSucceed() =>
        _filesOptionsValidator.Validate(null, TestFilesOptions.Create()).Succeeded.ShouldBeTrue();

    [Fact]
    public void Validate_WhenNoFolderIsConfigured_ShouldFail() =>
        _filesOptionsValidator.Validate(null, new FilesOptions()).Failed.ShouldBeTrue();

    [Fact]
    public void Validate_WhenAFormatIsUnknown_ShouldFailAndNameIt()
    {
        var result = _filesOptionsValidator.Validate(null, WithFolder("avatars", new FolderPolicyOptions
        {
            Formats = ["gif"],
            MaxBytes = 1024,
            Writers = ["rotamo-accounts"],
        }));

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("gif");
    }

    [Fact]
    public void Validate_WhenTheFolderNameIsNotAValidContainerName_ShouldFail()
    {
        var result = _filesOptionsValidator.Validate(null, WithFolder("Profile_Photos", new FolderPolicyOptions
        {
            Formats = ["png"],
            MaxBytes = 1024,
            Writers = ["rotamo-accounts"],
        }));

        result.Failed.ShouldBeTrue();
    }

    [Fact]
    public void Validate_WhenNoClientMayWrite_ShouldFail()
    {
        var result = _filesOptionsValidator.Validate(null, WithFolder("avatars", new FolderPolicyOptions
        {
            Formats = ["png"],
            MaxBytes = 1024,
            Writers = [],
        }));

        result.Failed.ShouldBeTrue();
    }

    [Fact]
    public void Validate_WhenTheLimitIsAboveTheMaximum_ShouldFail()
    {
        var result = _filesOptionsValidator.Validate(null, WithFolder("avatars", new FolderPolicyOptions
        {
            Formats = ["png"],
            MaxBytes = FolderPolicyOptions.MaximumAllowedBytes + 1,
            Writers = ["rotamo-accounts"],
        }));

        result.Failed.ShouldBeTrue();
    }

    private static FilesOptions WithFolder(
        string name,
        FolderPolicyOptions policy) =>
        new() { Folders = new Dictionary<string, FolderPolicyOptions> { [name] = policy } };
}
