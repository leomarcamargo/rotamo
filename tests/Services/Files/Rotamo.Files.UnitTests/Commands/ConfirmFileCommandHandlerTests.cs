using Microsoft.Extensions.Time.Testing;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Files.Application.Commands.ConfirmFile;
using Rotamo.Files.Application.Services;
using Rotamo.Files.Domain.Entities;
using Rotamo.Files.Domain.Enums;
using Rotamo.Files.TestSupport.Options;
using Rotamo.Files.UnitTests.Fakes;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Files.UnitTests.Commands;

public sealed class ConfirmFileCommandHandlerTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeStoredFileRepository _fakeStoredFileRepository = new();
    private readonly FakeTimeProvider _fakeTimeProvider = new(_now);
    private readonly ConfirmFileCommandHandler _confirmFileCommandHandler;

    public ConfirmFileCommandHandlerTests()
    {
        _confirmFileCommandHandler = new ConfirmFileCommandHandler(
            _fakeStoredFileRepository,
            new FolderPolicyService(MsOptions.Create(TestFilesOptions.Create())),
            _fakeTimeProvider);
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_ShouldMakeTheFileActive()
    {
        var storedFile = AddPendingFile(TestFilesOptions.ProfilePhotos);

        var fileDto = await _confirmFileCommandHandler.Handle(
            new ConfirmFileCommand(storedFile.Id, TestFilesOptions.AccountsClient),
            Cancellation);

        fileDto.Status.ShouldBe(FileStatus.Active);
        fileDto.ConfirmedAt.ShouldBe(_now);
        _fakeStoredFileRepository.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_WhenTheFileDoesNotExist_ShouldThrowEntityNotFoundException() =>
        await Should.ThrowAsync<EntityNotFoundException>(() =>
            _confirmFileCommandHandler.Handle(
                new ConfirmFileCommand(Guid.CreateVersion7(), TestFilesOptions.AccountsClient),
                Cancellation).AsTask());

    [Fact]
    public async Task Handle_WhenTheClientMayNotUseTheFolder_ShouldThrowForbiddenException()
    {
        var storedFile = AddPendingFile(TestFilesOptions.ProfilePhotos);

        await Should.ThrowAsync<ForbiddenException>(() =>
            _confirmFileCommandHandler.Handle(
                new ConfirmFileCommand(storedFile.Id, TestFilesOptions.FleetClient),
                Cancellation).AsTask());

        storedFile.Status.ShouldBe(FileStatus.Pending);
    }

    [Fact]
    public async Task Handle_WhenTheTimeIsOver_ShouldThrowBusinessException()
    {
        var storedFile = AddPendingFile(TestFilesOptions.ProfilePhotos);
        _fakeTimeProvider.Advance(TimeSpan.FromHours(2));

        await Should.ThrowAsync<BusinessException>(() =>
            _confirmFileCommandHandler.Handle(
                new ConfirmFileCommand(storedFile.Id, TestFilesOptions.AccountsClient),
                Cancellation).AsTask());
    }

    private StoredFile AddPendingFile(string folder)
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
