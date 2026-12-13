using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Rotamo.Accounts.Application.Constants;
using Rotamo.Accounts.Application.Options;
using Rotamo.Accounts.Application.Services;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.TestSupport.Fakes;
using Rotamo.Accounts.TestSupport.Images;
using Rotamo.Accounts.UnitTests.Fakes;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Accounts.UnitTests.Services;

public sealed class FileDeletionServiceTests
{
    private readonly FakeFileDeletionRepository _fakeFileDeletionRepository = new();
    private readonly FakeFilesClient _fakeFilesClient = new();
    private readonly FakeTimeProvider _timeProvider = new();
    private readonly FileDeletionService _fileDeletionService;

    public FileDeletionServiceTests() =>
        _fileDeletionService = new FileDeletionService(
            _fakeFileDeletionRepository,
            _fakeFilesClient,
            MsOptions.Create(new FileDeletionOptions { BatchSize = 2 }),
            NullLogger<FileDeletionService>.Instance);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private async Task<Guid> QueuedFileAsync()
    {
        var file = await _fakeFilesClient.UploadAsync(
            FileFolders.ProfilePhotos,
            Guid.CreateVersion7(),
            "photo.jpg",
            new MemoryStream(SampleImages.Jpeg()),
            Cancellation);

        _fakeFileDeletionRepository.Add(FileDeletion.Request(file.Id, _timeProvider));
        _timeProvider.Advance(TimeSpan.FromSeconds(1));
        return file.Id;
    }

    [Fact]
    public async Task DeletePendingAsync_ShouldDeleteTheFilesAndEmptyTheQueue()
    {
        await QueuedFileAsync();

        var deleted = await _fileDeletionService.DeletePendingAsync(Cancellation);

        deleted.ShouldBe(1);
        _fakeFilesClient.Files.ShouldBeEmpty();
        _fakeFileDeletionRepository.Queued.ShouldBeEmpty();
    }

    [Fact]
    public async Task DeletePendingAsync_ShouldDeleteOnlyOneBatchPerRun()
    {
        for (var index = 0; index < 3; index++)
            await QueuedFileAsync();

        var deleted = await _fileDeletionService.DeletePendingAsync(Cancellation);

        deleted.ShouldBe(2);
        _fakeFileDeletionRepository.Queued.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task DeletePendingAsync_WhenFilesIsDown_ShouldKeepEverythingQueuedAndNotThrow()
    {
        await QueuedFileAsync();
        _fakeFilesClient.IsUnavailable = true;

        var deleted = await _fileDeletionService.DeletePendingAsync(Cancellation);

        deleted.ShouldBe(0);
        _fakeFileDeletionRepository.Queued.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task DeletePendingAsync_WhenTheFileIsAlreadyGone_ShouldStillLeaveTheQueue()
    {
        var fileId = await QueuedFileAsync();
        await _fakeFilesClient.DeleteAsync(fileId, Cancellation);

        var deleted = await _fileDeletionService.DeletePendingAsync(Cancellation);

        deleted.ShouldBe(1);
        _fakeFileDeletionRepository.Queued.ShouldBeEmpty();
    }
}
