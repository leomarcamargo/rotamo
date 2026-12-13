using Microsoft.Extensions.Logging.Abstractions;
using Rotamo.Accounts.Application.Constants;
using Rotamo.Accounts.Application.Services;
using Rotamo.Accounts.TestSupport.Fakes;
using Rotamo.Accounts.TestSupport.Images;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Services;

public sealed class AccountFileServiceTests
{
    private readonly FakeFilesClient _fakeFilesClient = new();
    private readonly AccountFileService _accountFileService;

    public AccountFileServiceTests() =>
        _accountFileService = new AccountFileService(_fakeFilesClient, NullLogger<AccountFileService>.Instance);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private async Task<Guid> StoredFileAsync() =>
        (await _fakeFilesClient.UploadAsync(
            FileFolders.ProfilePhotos,
            Guid.CreateVersion7(),
            "photo.jpg",
            new MemoryStream(SampleImages.Jpeg()),
            Cancellation)).Id;

    [Fact]
    public async Task GetUrlAsync_WhenThereIsNoFile_ShouldReturnNull() =>
        (await _accountFileService.GetUrlAsync(null, Cancellation)).ShouldBeNull();

    [Fact]
    public async Task GetUrlAsync_ShouldReturnTheSignedUrl()
    {
        var fileId = await StoredFileAsync();

        var url = await _accountFileService.GetUrlAsync(fileId, Cancellation);

        url.ShouldNotBeNull().ToString().ShouldContain(fileId.ToString());
    }

    [Fact]
    public async Task GetUrlAsync_WhenFilesIsDown_ShouldReturnNullInsteadOfFailing()
    {
        var fileId = await StoredFileAsync();
        _fakeFilesClient.IsUnavailable = true;

        (await _accountFileService.GetUrlAsync(fileId, Cancellation)).ShouldBeNull();
    }

    [Fact]
    public async Task GetUrlAsync_WhenFilesRefusesTheToken_ShouldReturnNullInsteadOfFailing()
    {
        var fileId = await StoredFileAsync();
        _fakeFilesClient.RefusesToken = true;

        (await _accountFileService.GetUrlAsync(fileId, Cancellation)).ShouldBeNull();
    }

    [Fact]
    public async Task GetUrlsAsync_WhenThereAreNoFiles_ShouldNotCallFiles()
    {
        _fakeFilesClient.IsUnavailable = true;

        var urls = await _accountFileService.GetUrlsAsync([null, null], Cancellation);

        urls.ShouldBeEmpty();
    }

    [Fact]
    public async Task TryDeleteAsync_ShouldDeleteTheFileAndSayItWorked()
    {
        var fileId = await StoredFileAsync();

        var deleted = await _accountFileService.TryDeleteAsync(fileId, Cancellation);

        deleted.ShouldBeTrue();
        _fakeFilesClient.Files.ShouldBeEmpty();
    }

    [Fact]
    public async Task TryDeleteAsync_WhenFilesIsDown_ShouldNotThrowAndSayItFailed()
    {
        var fileId = await StoredFileAsync();
        _fakeFilesClient.IsUnavailable = true;

        var deleted = await _accountFileService.TryDeleteAsync(fileId, Cancellation);

        deleted.ShouldBeFalse();
        _fakeFilesClient.Files.ShouldHaveSingleItem();
    }
}
