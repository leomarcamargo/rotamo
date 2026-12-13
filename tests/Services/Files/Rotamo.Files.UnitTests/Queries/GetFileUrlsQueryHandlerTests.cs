using Microsoft.Extensions.Time.Testing;
using Rotamo.Files.Application.Options;
using Rotamo.Files.Application.Queries.GetFileUrls;
using Rotamo.Files.Application.Services;
using Rotamo.Files.Domain.Entities;
using Rotamo.Files.TestSupport.Options;
using Rotamo.Files.UnitTests.Fakes;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Files.UnitTests.Queries;

public sealed class GetFileUrlsQueryHandlerTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeStoredFileRepository _fakeStoredFileRepository = new();
    private readonly GetFileUrlsQueryHandler _getFileUrlsQueryHandler;

    public GetFileUrlsQueryHandlerTests()
    {
        var filesOptions = MsOptions.Create(TestFilesOptions.Create());

        _getFileUrlsQueryHandler = new GetFileUrlsQueryHandler(
            _fakeStoredFileRepository,
            new FolderPolicyService(filesOptions),
            new FileBlobService(new FakeStorageProvider(), filesOptions),
            filesOptions,
            new FakeTimeProvider(_now));
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_ShouldReturnOneSignedUrlPerFileThatTheClientMayRead()
    {
        var first = AddFile(TestFilesOptions.ProfilePhotos);
        var second = AddFile(TestFilesOptions.DriverLicenses);

        var urls = await _getFileUrlsQueryHandler.Handle(
            new GetFileUrlsQuery([first.Id, second.Id], TestFilesOptions.AccountsClient),
            Cancellation);

        urls.Select(url => url.Id).ShouldBe([first.Id, second.Id], ignoreOrder: true);
        urls.ShouldAllBe(url => url.ExpiresAt == _now.AddMinutes(5));
        urls.Single(url => url.Id == first.Id).Url.AbsolutePath.ShouldContain(first.BlobName);
    }

    [Fact]
    public async Task Handle_ShouldLeaveOutDeletedUnknownAndForeignFiles()
    {
        var readable = AddFile(TestFilesOptions.ProfilePhotos);
        var deleted = AddFile(TestFilesOptions.ProfilePhotos);
        deleted.MarkDeleted(_now);
        var foreign = AddFile(TestFilesOptions.VehicleImages);

        var urls = await _getFileUrlsQueryHandler.Handle(
            new GetFileUrlsQuery([readable.Id, deleted.Id, foreign.Id, Guid.CreateVersion7()], TestFilesOptions.AccountsClient),
            Cancellation);

        urls.Select(url => url.Id).ShouldBe([readable.Id]);
    }

    [Fact]
    public async Task Handle_WhenAnIdIsRepeated_ShouldReturnOneUrl()
    {
        var storedFile = AddFile(TestFilesOptions.ProfilePhotos);

        var urls = await _getFileUrlsQueryHandler.Handle(
            new GetFileUrlsQuery([storedFile.Id, storedFile.Id], TestFilesOptions.AccountsClient),
            Cancellation);

        urls.Count.ShouldBe(1);
    }

    private StoredFile AddFile(string folder)
    {
        var storedFile = StoredFile.Upload(
            folder,
            "photo.png",
            "image/png",
            "png",
            100,
            new string('a', 64),
            Guid.CreateVersion7(),
            TestFilesOptions.AccountsClient,
            _now,
            TimeSpan.FromHours(1));
        _fakeStoredFileRepository.Stored.Add(storedFile);

        return storedFile;
    }
}
