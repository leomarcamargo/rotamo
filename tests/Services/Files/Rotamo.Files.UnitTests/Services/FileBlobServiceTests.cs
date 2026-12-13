using Rotamo.Domain.Core.Exceptions;
using Rotamo.Files.Application.Options;
using Rotamo.Files.Application.Services;
using Rotamo.Files.TestSupport.Options;
using Rotamo.Files.UnitTests.Fakes;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Files.UnitTests.Services;

public sealed class FileBlobServiceTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void CreateReadUrl_WhenThereIsNoPublicEndpoint_ShouldKeepTheAddressOfTheStorage()
    {
        var fileBlobService = NewService(new FilesOptions());

        var url = fileBlobService.CreateReadUrl(TestFilesOptions.ProfilePhotos, "owner/file.png");

        url.Host.ShouldBe("storage.internal");
    }

    [Fact]
    public void CreateReadUrl_WhenThereIsAPublicEndpoint_ShouldReplaceOnlySchemeHostAndPort()
    {
        var fileBlobService = NewService(new FilesOptions { PublicBlobEndpoint = new Uri("https://files.example.com:8443") });

        var url = fileBlobService.CreateReadUrl(TestFilesOptions.ProfilePhotos, "owner/file.png");

        url.Scheme.ShouldBe("https");
        url.Host.ShouldBe("files.example.com");
        url.Port.ShouldBe(8443);
        url.AbsolutePath.ShouldBe("/devstoreaccount1/profile-photos/owner/file.png");
        url.Query.ShouldContain("sig=fake");
    }

    [Fact]
    public async Task UploadAsync_WhenTheStorageFails_ShouldThrowDependencyUnavailableException()
    {
        var fakeStorageProvider = new FakeStorageProvider { FailUploads = true };
        var fileBlobService = new FileBlobService(fakeStorageProvider, MsOptions.Create(new FilesOptions()));
        await using var content = new MemoryStream([1, 2, 3]);

        await Should.ThrowAsync<DependencyUnavailableException>(() =>
            fileBlobService.UploadAsync(TestFilesOptions.ProfilePhotos, "a.png", content, "image/png", Cancellation));
    }

    private static FileBlobService NewService(FilesOptions filesOptions) =>
        new(new FakeStorageProvider(), MsOptions.Create(filesOptions));
}
