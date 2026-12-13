using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Rotamo.Accounts.Application.Commands.UploadPhoto;
using Rotamo.Accounts.Application.Constants;
using Rotamo.Accounts.Application.Services;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.TestSupport.Fakes;
using Rotamo.Accounts.TestSupport.Images;
using Rotamo.Accounts.UnitTests.Fakes;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Commands;

public sealed class UploadPhotoCommandHandlerTests
{
    private readonly FakeAccountRepository _fakeAccountRepository = new();
    private readonly FakeFilesClient _fakeFilesClient = new();
    private readonly FakeFileDeletionRepository _fakeFileDeletionRepository = new();
    private readonly UploadPhotoCommandHandler _uploadPhotoCommandHandler;
    private readonly Account _account = Account.Register(Guid.CreateVersion7(), "Ana", "ana@demo.rotamo.local");

    public UploadPhotoCommandHandlerTests()
    {
        _fakeAccountRepository.Stored.Add(_account);
        var accountFileService = new AccountFileService(_fakeFilesClient, NullLogger<AccountFileService>.Instance);

        _uploadPhotoCommandHandler = new UploadPhotoCommandHandler(
            _fakeAccountRepository,
            _fakeFileDeletionRepository,
            _fakeFilesClient,
            accountFileService,
            new FakeTimeProvider());
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static UploadPhotoCommand CommandFor(
        Guid accountId,
        byte[] bytes) => new(accountId, new MemoryStream(bytes), bytes.Length, "photo.jpg");

    [Fact]
    public async Task Handle_ShouldStoreAndConfirmThePhotoAndReturnItsUrl()
    {
        var account = await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Jpeg()), Cancellation);

        account.PhotoUrl.ShouldNotBeNull();
        var file = _fakeFilesClient.FilesOf(_account.Id, FileFolders.ProfilePhotos).ShouldHaveSingleItem();
        file.Confirmed.ShouldBeTrue();
        _account.PhotoFileId.ShouldBe(file.Id);
    }

    [Fact]
    public async Task Handle_WhenThereIsAPhoto_ShouldDeleteThePreviousFile()
    {
        await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Jpeg()), Cancellation);
        var first = _account.PhotoFileId;

        await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Png()), Cancellation);

        _account.PhotoFileId.ShouldNotBe(first);
        _fakeFilesClient.FilesOf(_account.Id, FileFolders.ProfilePhotos).ShouldHaveSingleItem().Id.ShouldBe(_account.PhotoFileId!.Value);
    }

    [Fact]
    public async Task Handle_WhenThePreviousFileIsDeleted_ShouldLeaveNothingInTheQueue()
    {
        await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Jpeg()), Cancellation);

        await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Png()), Cancellation);

        _fakeFileDeletionRepository.Queued.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenThePreviousFileCannotBeDeleted_ShouldKeepItQueuedForTheRetry()
    {
        await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Jpeg()), Cancellation);
        var previous = _account.PhotoFileId!.Value;
        _fakeFilesClient.DeleteFails = true;

        var result = await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Png()), Cancellation);

        result.PhotoUrl.ShouldNotBeNull();
        _fakeFileDeletionRepository.Queued.ShouldHaveSingleItem().FileId.ShouldBe(previous);
    }

    [Fact]
    public async Task Handle_WhenTheAccountCannotBeSaved_ShouldDeleteTheNewFileAndRethrow()
    {
        _fakeAccountRepository.SaveFailure = new BusinessException("The account was changed by another request. Try again");

        await Should.ThrowAsync<BusinessException>(
            async () => await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Jpeg()), Cancellation));

        _fakeFilesClient.Files.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenTheConfirmationFails_ShouldDeleteTheNewFileAndKeepTheCurrentPhoto()
    {
        await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Jpeg()), Cancellation);
        var current = _account.PhotoFileId;
        _fakeFilesClient.ConfirmFails = true;

        await Should.ThrowAsync<DependencyUnavailableException>(
            async () => await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Png()), Cancellation));

        _account.PhotoFileId.ShouldBe(current);
        _fakeFilesClient.Files.ShouldHaveSingleItem().Id.ShouldBe(current!.Value);
    }

    [Fact]
    public async Task Handle_WhenTheFileIsNotAnImage_ShouldRefuseAndKeepTheCurrentPhoto()
    {
        await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Jpeg()), Cancellation);
        var current = _account.PhotoFileId;

        await Should.ThrowAsync<ValidationException>(
            async () => await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Executable()), Cancellation));

        _account.PhotoFileId.ShouldBe(current);
        _fakeFilesClient.Files.ShouldHaveSingleItem().Id.ShouldBe(current!.Value);
    }

    [Fact]
    public async Task Handle_WhenFilesIsDown_ShouldRefuseTheUploadAndKeepTheAccountAsItWas()
    {
        _fakeFilesClient.IsUnavailable = true;

        await Should.ThrowAsync<DependencyUnavailableException>(
            async () => await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Jpeg()), Cancellation));

        _account.PhotoFileId.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_WhenTheAccountDoesNotExist_ShouldThrowNotFound() =>
        await Should.ThrowAsync<EntityNotFoundException>(
            async () => await _uploadPhotoCommandHandler.Handle(CommandFor(Guid.CreateVersion7(), SampleImages.Jpeg()), Cancellation));
}
