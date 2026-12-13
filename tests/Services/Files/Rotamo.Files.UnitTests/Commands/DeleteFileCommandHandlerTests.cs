using Microsoft.Extensions.Time.Testing;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Files.Application.Commands.DeleteFile;
using Rotamo.Files.Application.Services;
using Rotamo.Files.Domain.Entities;
using Rotamo.Files.Domain.Enums;
using Rotamo.Files.TestSupport.Options;
using Rotamo.Files.UnitTests.Fakes;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Files.UnitTests.Commands;

public sealed class DeleteFileCommandHandlerTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeStoredFileRepository _fakeStoredFileRepository = new();
    private readonly FakeStorageProvider _fakeStorageProvider = new();
    private readonly DeleteFileCommandHandler _deleteFileCommandHandler;

    public DeleteFileCommandHandlerTests()
    {
        var filesOptions = MsOptions.Create(TestFilesOptions.Create());

        _deleteFileCommandHandler = new DeleteFileCommandHandler(
            _fakeStoredFileRepository,
            new FolderPolicyService(filesOptions),
            new FileBlobService(_fakeStorageProvider, filesOptions),
            new FakeTimeProvider(_now));
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_ShouldDeleteTheBlobAndMarkTheFileDeleted()
    {
        var storedFile = AddFile();

        await _deleteFileCommandHandler.Handle(new DeleteFileCommand(storedFile.Id, TestFilesOptions.AccountsClient), Cancellation);

        storedFile.Status.ShouldBe(FileStatus.Deleted);
        storedFile.DeletedAt.ShouldBe(_now);
        _fakeStorageProvider.NamesIn(TestFilesOptions.ProfilePhotos).ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenTheFileIsAlreadyDeleted_ShouldChangeNothing()
    {
        var storedFile = AddFile();
        storedFile.MarkDeleted(_now.AddDays(-1));

        await _deleteFileCommandHandler.Handle(new DeleteFileCommand(storedFile.Id, TestFilesOptions.AccountsClient), Cancellation);

        storedFile.DeletedAt.ShouldBe(_now.AddDays(-1));
        _fakeStoredFileRepository.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_WhenTheFileDoesNotExist_ShouldThrowEntityNotFoundException() =>
        await Should.ThrowAsync<EntityNotFoundException>(() =>
            _deleteFileCommandHandler.Handle(new DeleteFileCommand(Guid.CreateVersion7(), TestFilesOptions.AccountsClient), Cancellation).AsTask());

    [Fact]
    public async Task Handle_WhenTheClientMayNotUseTheFolder_ShouldThrowForbiddenExceptionAndKeepTheBlob()
    {
        var storedFile = AddFile();

        await Should.ThrowAsync<ForbiddenException>(() =>
            _deleteFileCommandHandler.Handle(new DeleteFileCommand(storedFile.Id, TestFilesOptions.FleetClient), Cancellation).AsTask());

        _fakeStorageProvider.NamesIn(TestFilesOptions.ProfilePhotos).ShouldBe([storedFile.BlobName]);
        storedFile.Status.ShouldBe(FileStatus.Pending);
    }

    [Fact]
    public async Task Handle_WhenTheStorageIsDown_ShouldThrowDependencyUnavailableExceptionAndKeepTheRecord()
    {
        var storedFile = AddFile();
        _fakeStorageProvider.FailDeletes = true;

        await Should.ThrowAsync<DependencyUnavailableException>(() =>
            _deleteFileCommandHandler.Handle(new DeleteFileCommand(storedFile.Id, TestFilesOptions.AccountsClient), Cancellation).AsTask());

        storedFile.Status.ShouldBe(FileStatus.Pending);
    }

    private StoredFile AddFile()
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
            _now,
            TimeSpan.FromHours(1));
        _fakeStoredFileRepository.Stored.Add(storedFile);
        _fakeStorageProvider.Add(TestFilesOptions.ProfilePhotos, storedFile.BlobName, _now);

        return storedFile;
    }
}
