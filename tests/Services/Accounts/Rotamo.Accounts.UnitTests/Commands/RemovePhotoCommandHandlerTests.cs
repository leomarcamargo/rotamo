using Rotamo.Accounts.Application.Commands.RemovePhoto;
using Rotamo.Accounts.Application.Constants;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.TestSupport.Fakes;
using Rotamo.Accounts.TestSupport.Images;
using Rotamo.Accounts.UnitTests.Fakes;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Commands;

public sealed class RemovePhotoCommandHandlerTests
{
    private readonly FakeAccountRepository _fakeAccountRepository = new();
    private readonly FakeFilesClient _fakeFilesClient = new();
    private readonly RemovePhotoCommandHandler _removePhotoCommandHandler;
    private readonly Account _account = Account.Register(Guid.CreateVersion7(), "Ana", "ana@demo.rotamo.local");

    public RemovePhotoCommandHandlerTests()
    {
        _fakeAccountRepository.Stored.Add(_account);
        _removePhotoCommandHandler = new RemovePhotoCommandHandler(_fakeAccountRepository, _fakeFilesClient);
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private async Task GivenAPhotoAsync()
    {
        var file = await _fakeFilesClient.UploadAsync(
            FileFolders.ProfilePhotos,
            _account.Id,
            "photo.jpg",
            new MemoryStream(SampleImages.Jpeg()),
            Cancellation);

        _account.ReplacePhoto(file.Id);
    }

    [Fact]
    public async Task Handle_ShouldDeleteTheFileAndClearTheReference()
    {
        await GivenAPhotoAsync();

        var result = await _removePhotoCommandHandler.Handle(new RemovePhotoCommand(_account.Id), Cancellation);

        result.PhotoUrl.ShouldBeNull();
        _account.PhotoFileId.ShouldBeNull();
        _fakeFilesClient.Files.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenThereIsNoPhoto_ShouldDoNothing()
    {
        var result = await _removePhotoCommandHandler.Handle(new RemovePhotoCommand(_account.Id), Cancellation);

        result.PhotoUrl.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_WhenFilesIsDown_ShouldRefuseAndKeepTheFile()
    {
        await GivenAPhotoAsync();
        _fakeFilesClient.IsUnavailable = true;

        await Should.ThrowAsync<DependencyUnavailableException>(
            async () => await _removePhotoCommandHandler.Handle(new RemovePhotoCommand(_account.Id), Cancellation));

        _fakeFilesClient.Files.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Handle_WhenTheAccountDoesNotExist_ShouldThrowNotFound() =>
        await Should.ThrowAsync<EntityNotFoundException>(
            async () => await _removePhotoCommandHandler.Handle(new RemovePhotoCommand(Guid.CreateVersion7()), Cancellation));
}
