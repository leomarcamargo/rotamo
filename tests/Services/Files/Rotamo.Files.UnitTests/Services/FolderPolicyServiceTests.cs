using FluentValidation;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Files.Application.Services;
using Rotamo.Files.TestSupport.Options;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Files.UnitTests.Services;

public sealed class FolderPolicyServiceTests
{
    private readonly FolderPolicyService _folderPolicyService = new(MsOptions.Create(TestFilesOptions.Create()));

    [Fact]
    public void GetForUpload_ShouldReturnTheFormatsAndTheLimitOfTheFolder()
    {
        var policy = _folderPolicyService.GetForUpload(TestFilesOptions.DriverLicenses, TestFilesOptions.AccountsClient);

        policy.MaxBytes.ShouldBe(5 * 1024 * 1024);
        policy.Formats.Select(format => format.Name).ShouldBe(["jpeg", "png", "webp", "pdf"]);
    }

    [Fact]
    public void GetForUpload_WhenTheFolderDoesNotExist_ShouldThrowValidationException() =>
        Should.Throw<ValidationException>(() => _folderPolicyService.GetForUpload("receipts", TestFilesOptions.AccountsClient));

    [Fact]
    public void GetForUpload_WhenTheClientMayNotWriteTheFolder_ShouldThrowForbiddenException() =>
        Should.Throw<ForbiddenException>(() => _folderPolicyService.GetForUpload(TestFilesOptions.ProfilePhotos, TestFilesOptions.FleetClient));

    [Fact]
    public void EnsureCanManage_WhenTheClientMayNotUseTheFolder_ShouldThrowForbiddenException() =>
        Should.Throw<ForbiddenException>(() => _folderPolicyService.EnsureCanManage(TestFilesOptions.VehicleImages, TestFilesOptions.AccountsClient));

    [Fact]
    public void CanManage_WhenTheFolderIsNoLongerConfigured_ShouldBeFalse() =>
        _folderPolicyService.CanManage("old-folder", TestFilesOptions.AccountsClient).ShouldBeFalse();

    [Fact]
    public void CanManage_WhenTheClientWritesTheFolder_ShouldBeTrue() =>
        _folderPolicyService.CanManage(TestFilesOptions.VehicleImages, TestFilesOptions.FleetClient).ShouldBeTrue();
}
