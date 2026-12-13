using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Rotamo.Accounts.Application.Commands.UploadPhoto;
using Rotamo.Accounts.Application.Options;
using Rotamo.Accounts.Application.Services;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.TestSupport.Images;
using Rotamo.Accounts.UnitTests.Fakes;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Accounts.UnitTests.Commands;

public sealed class UploadPhotoCommandHandlerTests
{
    private readonly FakeAccountRepository _fakeAccountRepository = new();
    private readonly FakeStorageProvider _fakeStorageProvider = new();
    private readonly UploadPhotoCommandHandler _uploadPhotoCommandHandler;
    private readonly Account _account = Account.Register(Guid.CreateVersion7(), "Ana", "ana@demo.rotamo.local");

    public UploadPhotoCommandHandlerTests()
    {
        _fakeAccountRepository.Stored.Add(_account);
        var photoService = new PhotoService(
            _fakeStorageProvider,
            MsOptions.Create(new PhotoOptions()),
            NullLogger<PhotoService>.Instance);

        _uploadPhotoCommandHandler = new UploadPhotoCommandHandler(_fakeAccountRepository, photoService);
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static UploadPhotoCommand CommandFor(
        Guid accountId,
        byte[] bytes) => new(accountId, new MemoryStream(bytes), bytes.Length);

    [Fact]
    public async Task Handle_ShouldStoreThePhotoAndReturnItsUrl()
    {
        var account = await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Jpeg()), Cancellation);

        account.PhotoUrl.ShouldNotBeNull();
        _fakeStorageProvider.NamesIn("profile-photos").ShouldBe([_account.PhotoBlobName!]);
    }

    [Fact]
    public async Task Handle_WhenThereIsAPhoto_ShouldDeleteThePreviousVersion()
    {
        await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Jpeg()), Cancellation);
        var first = _account.PhotoBlobName!;

        await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Png()), Cancellation);

        _account.PhotoBlobName.ShouldNotBe(first);
        _fakeStorageProvider.NamesIn("profile-photos").ShouldBe([_account.PhotoBlobName!]);
    }

    [Fact]
    public async Task Handle_WhenTheAccountCannotBeSaved_ShouldDeleteTheNewBlobAndRethrow()
    {
        _fakeAccountRepository.SaveFailure = new BusinessException("The account was changed by another request. Try again");

        await Should.ThrowAsync<BusinessException>(
            async () => await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Jpeg()), Cancellation));

        _fakeStorageProvider.NamesIn("profile-photos").ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenTheFileIsNotAnImage_ShouldRefuseAndKeepTheCurrentPhoto()
    {
        await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Jpeg()), Cancellation);
        var current = _account.PhotoBlobName;

        await Should.ThrowAsync<ValidationException>(
            async () => await _uploadPhotoCommandHandler.Handle(CommandFor(_account.Id, SampleImages.Executable()), Cancellation));

        _account.PhotoBlobName.ShouldBe(current);
        _fakeStorageProvider.NamesIn("profile-photos").ShouldBe([current!]);
    }

    [Fact]
    public async Task Handle_WhenTheAccountDoesNotExist_ShouldThrowNotFound() =>
        await Should.ThrowAsync<EntityNotFoundException>(
            async () => await _uploadPhotoCommandHandler.Handle(CommandFor(Guid.CreateVersion7(), SampleImages.Jpeg()), Cancellation));
}
