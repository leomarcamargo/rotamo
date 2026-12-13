using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Rotamo.Accounts.Application.Options;
using Rotamo.Accounts.Application.Services;
using Rotamo.Accounts.TestSupport.Images;
using Rotamo.Accounts.UnitTests.Fakes;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Accounts.UnitTests.Services;

public sealed class PhotoServiceTests
{
    private readonly FakeStorageProvider _fakeStorageProvider = new();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private PhotoService CreateService(PhotoOptions? options = null) =>
        new(_fakeStorageProvider, MsOptions.Create(options ?? new PhotoOptions()), NullLogger<PhotoService>.Instance);

    [Theory]
    [InlineData("jpg", "image/jpeg")]
    [InlineData("png", "image/png")]
    [InlineData("webp", "image/webp")]
    public async Task StoreAsync_ShouldWriteTheBlobWithTheTypeOfItsBytes(
        string extension,
        string contentType)
    {
        var accountId = Guid.CreateVersion7();
        var bytes = extension switch
        {
            "jpg" => SampleImages.Jpeg(),
            "png" => SampleImages.Png(),
            _ => SampleImages.Webp(),
        };
        using var content = new MemoryStream(bytes);

        var stored = await CreateService().StoreAsync(accountId, content, Cancellation);

        stored.Extension.ShouldBe(extension);
        stored.BlobName.ShouldBe($"{accountId}/{stored.Version}.{extension}");
        _fakeStorageProvider.NamesIn("profile-photos").ShouldBe([stored.BlobName]);
        _fakeStorageProvider.ContentTypeOf("profile-photos", stored.BlobName).ShouldBe(contentType);
    }

    [Fact]
    public async Task StoreAsync_ShouldUploadTheWholeFileIncludingTheBytesReadToRecognizeIt()
    {
        var bytes = SampleImages.Png(size: 5000);
        using var content = new MemoryStream(bytes);

        var stored = await CreateService().StoreAsync(Guid.CreateVersion7(), content, Cancellation);

        await using var downloaded = await _fakeStorageProvider.DownloadAsync("profile-photos", stored.BlobName, Cancellation);
        using var copy = new MemoryStream();
        await downloaded!.CopyToAsync(copy, Cancellation);
        copy.ToArray().ShouldBe(bytes);
    }

    [Fact]
    public async Task StoreAsync_WhenTheFileIsNotAnImage_ShouldRefuseAndStoreNothing()
    {
        using var content = new MemoryStream(SampleImages.Executable());

        var exception = await Should.ThrowAsync<ValidationException>(
            async () => await CreateService().StoreAsync(Guid.CreateVersion7(), content, Cancellation));

        exception.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("photo");
        _fakeStorageProvider.NamesIn("profile-photos").ShouldBeEmpty();
    }

    [Fact]
    public async Task DeleteAsync_WhenTheStorageFails_ShouldNotThrow()
    {
        _fakeStorageProvider.FailDeletes = true;

        await Should.NotThrowAsync(async () => await CreateService().DeleteAsync("a/b.jpg", Cancellation));
    }

    [Fact]
    public async Task DeleteAsync_WhenThereIsNoBlob_ShouldDoNothing() =>
        await Should.NotThrowAsync(async () => await CreateService().DeleteAsync(null, Cancellation));

    [Fact]
    public void CreateUrl_WhenThereIsNoBlob_ShouldReturnNothing() =>
        CreateService().CreateUrl(null).ShouldBeNull();

    [Fact]
    public void CreateUrl_ShouldSignTheBlobWithTheShortValidity()
    {
        var url = CreateService(new PhotoOptions { UrlValidity = TimeSpan.FromMinutes(3) }).CreateUrl("a/b.jpg");

        url.ShouldNotBeNull().AbsolutePath.ShouldBe("/devstoreaccount1/profile-photos/a/b.jpg");
        url.Query.ShouldContain("se=180");
    }

    [Fact]
    public void CreateUrl_WhenThereIsAPublicEndpoint_ShouldReplaceOnlyTheAddress()
    {
        var options = new PhotoOptions { PublicBlobEndpoint = new Uri("http://localhost:10000") };

        var url = CreateService(options).CreateUrl("a/b.jpg");

        url.ShouldNotBeNull().Host.ShouldBe("localhost");
        url.Port.ShouldBe(10000);
        url.AbsolutePath.ShouldBe("/devstoreaccount1/profile-photos/a/b.jpg");
        url.Query.ShouldContain("sig=fake");
    }
}
