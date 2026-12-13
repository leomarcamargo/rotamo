using Rotamo.Domain.Core.Exceptions;
using Rotamo.Files.Application.Queries.GetFile;
using Rotamo.Files.Application.Services;
using Rotamo.Files.Domain.Entities;
using Rotamo.Files.TestSupport.Options;
using Rotamo.Files.UnitTests.Fakes;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Files.UnitTests.Queries;

public sealed class GetFileQueryHandlerTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeStoredFileRepository _fakeStoredFileRepository = new();
    private readonly GetFileQueryHandler _getFileQueryHandler;

    public GetFileQueryHandlerTests()
    {
        _getFileQueryHandler = new GetFileQueryHandler(
            _fakeStoredFileRepository,
            new FolderPolicyService(MsOptions.Create(TestFilesOptions.Create())));
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_ShouldReturnTheMetadataOfTheFile()
    {
        var storedFile = AddFile();

        var fileDto = await _getFileQueryHandler.Handle(
            new GetFileQuery(storedFile.Id, TestFilesOptions.AccountsClient),
            Cancellation);

        fileDto.Id.ShouldBe(storedFile.Id);
        fileDto.Folder.ShouldBe(TestFilesOptions.ProfilePhotos);
    }

    [Fact]
    public async Task Handle_WhenTheFileDoesNotExist_ShouldThrowEntityNotFoundException() =>
        await Should.ThrowAsync<EntityNotFoundException>(() =>
            _getFileQueryHandler.Handle(
                new GetFileQuery(Guid.CreateVersion7(), TestFilesOptions.AccountsClient),
                Cancellation).AsTask());

    [Fact]
    public async Task Handle_WhenTheFileIsDeleted_ShouldThrowEntityNotFoundException()
    {
        var storedFile = AddFile();
        storedFile.MarkDeleted(_now);

        await Should.ThrowAsync<EntityNotFoundException>(() =>
            _getFileQueryHandler.Handle(
                new GetFileQuery(storedFile.Id, TestFilesOptions.AccountsClient),
                Cancellation).AsTask());
    }

    [Fact]
    public async Task Handle_WhenTheClientMayNotUseTheFolder_ShouldThrowForbiddenException()
    {
        var storedFile = AddFile();

        await Should.ThrowAsync<ForbiddenException>(() =>
            _getFileQueryHandler.Handle(
                new GetFileQuery(storedFile.Id, TestFilesOptions.FleetClient),
                Cancellation).AsTask());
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

        return storedFile;
    }
}
