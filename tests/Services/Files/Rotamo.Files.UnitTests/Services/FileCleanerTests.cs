using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Rotamo.Files.Application.Services;
using Rotamo.Files.Domain.Entities;
using Rotamo.Files.Domain.Enums;
using Rotamo.Files.TestSupport.Options;
using Rotamo.Files.UnitTests.Fakes;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Files.UnitTests.Services;

public sealed class FileCleanerTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeStoredFileRepository _fakeStoredFileRepository = new();
    private readonly FakeStorageProvider _fakeStorageProvider = new();
    private readonly FileCleaner _fileCleaner;

    public FileCleanerTests()
    {
        var filesOptions = MsOptions.Create(TestFilesOptions.Create());

        _fileCleaner = new FileCleaner(
            _fakeStoredFileRepository,
            new FileBlobService(_fakeStorageProvider, filesOptions),
            new FolderPolicyService(filesOptions),
            filesOptions,
            new FakeTimeProvider(_now),
            NullLogger<FileCleaner>.Instance);
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CleanAsync_ShouldDeleteThePendingFilesThatExpiredAndKeepTheRest()
    {
        var expired = AddFile(uploadedAt: _now.AddHours(-2));
        var waiting = AddFile(uploadedAt: _now.AddMinutes(-10));
        var confirmed = AddFile(uploadedAt: _now.AddHours(-5));
        confirmed.Confirm(_now.AddHours(-5).AddMinutes(10));

        var result = await _fileCleaner.CleanAsync(Cancellation);

        result.ExpiredFiles.ShouldBe(1);
        expired.Status.ShouldBe(FileStatus.Deleted);
        waiting.Status.ShouldBe(FileStatus.Pending);
        confirmed.Status.ShouldBe(FileStatus.Active);
        _fakeStorageProvider.NamesIn(TestFilesOptions.ProfilePhotos).ShouldBe([waiting.BlobName, confirmed.BlobName], ignoreOrder: true);
    }

    [Fact]
    public async Task CleanAsync_ShouldDeleteOnlyTheOldBlobsThatNoRecordPointsAt()
    {
        var known = AddFile(uploadedAt: _now.AddMinutes(-5));
        var oldOrphan = $"{Guid.CreateVersion7():N}/{Guid.CreateVersion7():N}.png";
        var recentOrphan = $"{Guid.CreateVersion7():N}/{Guid.CreateVersion7():N}.png";
        _fakeStorageProvider.Add(TestFilesOptions.ProfilePhotos, oldOrphan, _now.AddHours(-2));
        _fakeStorageProvider.Add(TestFilesOptions.ProfilePhotos, recentOrphan, _now.AddMinutes(-10));

        var result = await _fileCleaner.CleanAsync(Cancellation);

        result.OrphanBlobs.ShouldBe(1);
        _fakeStorageProvider.NamesIn(TestFilesOptions.ProfilePhotos).ShouldBe([known.BlobName, recentOrphan], ignoreOrder: true);
    }

    [Fact]
    public async Task CleanAsync_WhenADeletedRecordStillHasItsBlob_ShouldDeleteTheBlob()
    {
        var deleted = AddFile(uploadedAt: _now.AddHours(-3));
        deleted.MarkDeleted(_now.AddHours(-2));

        var result = await _fileCleaner.CleanAsync(Cancellation);

        result.OrphanBlobs.ShouldBe(1);
        _fakeStorageProvider.NamesIn(TestFilesOptions.ProfilePhotos).ShouldBeEmpty();
    }

    [Fact]
    public async Task CleanAsync_WhenTheStorageIsDown_ShouldKeepTheExpiredFileForTheNextRun()
    {
        var expired = AddFile(uploadedAt: _now.AddHours(-2));
        _fakeStorageProvider.FailDeletes = true;

        var result = await _fileCleaner.CleanAsync(Cancellation);

        result.ExpiredFiles.ShouldBe(0);
        expired.Status.ShouldBe(FileStatus.Pending);

        _fakeStorageProvider.FailDeletes = false;
        (await _fileCleaner.CleanAsync(Cancellation)).ExpiredFiles.ShouldBe(1);
    }

    [Fact]
    public async Task CleanAsync_WhenNothingIsLeftToClean_ShouldReturnZeros()
    {
        var result = await _fileCleaner.CleanAsync(Cancellation);

        result.ExpiredFiles.ShouldBe(0);
        result.OrphanBlobs.ShouldBe(0);
    }

    private StoredFile AddFile(DateTimeOffset uploadedAt)
    {
        var storedFile = StoredFile.Upload(
            TestFilesOptions.ProfilePhotos,
            "photo.png",
            "image/png",
            "png",
            100,
            new string('a', 64),
            Guid.CreateVersion7(),
            TestFilesOptions.AccountsClient,
            uploadedAt,
            TimeSpan.FromHours(1));
        _fakeStoredFileRepository.Stored.Add(storedFile);
        _fakeStorageProvider.Add(TestFilesOptions.ProfilePhotos, storedFile.BlobName, uploadedAt);

        return storedFile;
    }
}
