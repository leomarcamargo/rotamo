using Microsoft.Extensions.Time.Testing;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Files.Application.Commands.DeleteFilesByOwner;
using Rotamo.Files.Application.Services;
using Rotamo.Files.Domain.Entities;
using Rotamo.Files.Domain.Enums;
using Rotamo.Files.TestSupport.Options;
using Rotamo.Files.UnitTests.Fakes;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Files.UnitTests.Commands;

public sealed class DeleteFilesByOwnerCommandHandlerTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeStoredFileRepository _fakeStoredFileRepository = new();
    private readonly FakeStorageProvider _fakeStorageProvider = new();
    private readonly DeleteFilesByOwnerCommandHandler _deleteFilesByOwnerCommandHandler;

    public DeleteFilesByOwnerCommandHandlerTests()
    {
        var filesOptions = MsOptions.Create(TestFilesOptions.Create());

        _deleteFilesByOwnerCommandHandler = new DeleteFilesByOwnerCommandHandler(
            _fakeStoredFileRepository,
            new FolderPolicyService(filesOptions),
            new FileBlobService(_fakeStorageProvider, filesOptions),
            new FakeTimeProvider(_now));
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_ShouldDeleteOnlyTheFilesOfTheOwnerInTheFolder()
    {
        var ownerId = Guid.CreateVersion7();
        var first = AddFile(ownerId, TestFilesOptions.ProfilePhotos);
        var second = AddFile(ownerId, TestFilesOptions.ProfilePhotos);
        var otherFolder = AddFile(ownerId, TestFilesOptions.DriverLicenses);
        var otherOwner = AddFile(Guid.CreateVersion7(), TestFilesOptions.ProfilePhotos);

        await _deleteFilesByOwnerCommandHandler.Handle(
            new DeleteFilesByOwnerCommand(ownerId, TestFilesOptions.ProfilePhotos, TestFilesOptions.AccountsClient),
            Cancellation);

        first.Status.ShouldBe(FileStatus.Deleted);
        second.Status.ShouldBe(FileStatus.Deleted);
        otherFolder.Status.ShouldBe(FileStatus.Pending);
        otherOwner.Status.ShouldBe(FileStatus.Pending);
        _fakeStorageProvider.NamesIn(TestFilesOptions.ProfilePhotos).ShouldBe([otherOwner.BlobName]);
    }

    [Fact]
    public async Task Handle_WhenTheOwnerHasNoFiles_ShouldSucceed() =>
        await _deleteFilesByOwnerCommandHandler.Handle(
            new DeleteFilesByOwnerCommand(Guid.CreateVersion7(), TestFilesOptions.ProfilePhotos, TestFilesOptions.AccountsClient),
            Cancellation);

    [Fact]
    public async Task Handle_WhenTheClientMayNotUseTheFolder_ShouldThrowForbiddenException()
    {
        var ownerId = Guid.CreateVersion7();
        var storedFile = AddFile(ownerId, TestFilesOptions.ProfilePhotos);

        await Should.ThrowAsync<ForbiddenException>(() =>
            _deleteFilesByOwnerCommandHandler.Handle(
                new DeleteFilesByOwnerCommand(ownerId, TestFilesOptions.ProfilePhotos, TestFilesOptions.FleetClient),
                Cancellation).AsTask());

        storedFile.Status.ShouldBe(FileStatus.Pending);
    }

    [Fact]
    public async Task Handle_ShouldSaveEachFileRightAfterItsBlobIsDeleted()
    {
        var ownerId = Guid.CreateVersion7();
        AddFile(ownerId, TestFilesOptions.ProfilePhotos);
        AddFile(ownerId, TestFilesOptions.ProfilePhotos);

        await _deleteFilesByOwnerCommandHandler.Handle(
            new DeleteFilesByOwnerCommand(ownerId, TestFilesOptions.ProfilePhotos, TestFilesOptions.AccountsClient),
            Cancellation);

        _fakeStoredFileRepository.SaveCount.ShouldBe(2);
    }

    [Fact]
    public async Task Handle_WhenTheStorageIsDown_ShouldThrowDependencyUnavailableExceptionAndSaveNothing()
    {
        var ownerId = Guid.CreateVersion7();
        AddFile(ownerId, TestFilesOptions.ProfilePhotos);
        _fakeStorageProvider.FailDeletes = true;

        await Should.ThrowAsync<DependencyUnavailableException>(() =>
            _deleteFilesByOwnerCommandHandler.Handle(
                new DeleteFilesByOwnerCommand(ownerId, TestFilesOptions.ProfilePhotos, TestFilesOptions.AccountsClient),
                Cancellation).AsTask());

        _fakeStoredFileRepository.SaveCount.ShouldBe(0);
    }

    private StoredFile AddFile(
        Guid ownerId,
        string folder)
    {
        var storedFile = StoredFile.Upload(
            folder,
            "photo.png",
            "image/png",
            "png",
            100,
            new string('a', 64),
            ownerId,
            TestFilesOptions.AccountsClient,
            _now,
            TimeSpan.FromHours(1));
        _fakeStoredFileRepository.Stored.Add(storedFile);
        _fakeStorageProvider.Add(folder, storedFile.BlobName, _now);

        return storedFile;
    }
}
