using Microsoft.Extensions.Time.Testing;
using Rotamo.Accounts.Application.Commands.DeleteAccount;
using Rotamo.Accounts.Application.Constants;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.TestSupport.Fakes;
using Rotamo.Accounts.TestSupport.Images;
using Rotamo.Accounts.UnitTests.Fakes;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Commands;

public sealed class DeleteAccountCommandHandlerTests
{
    private readonly FakeAccountRepository _fakeAccountRepository = new();
    private readonly FakeFilesClient _fakeFilesClient = new();
    private readonly DeleteAccountCommandHandler _deleteAccountCommandHandler;

    public DeleteAccountCommandHandlerTests() =>
        _deleteAccountCommandHandler = new DeleteAccountCommandHandler(_fakeAccountRepository, _fakeFilesClient);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private async Task<Account> GivenAnAccountWithFilesAsync()
    {
        var account = Account.Register(Guid.CreateVersion7(), "Ana", "ana@demo.rotamo.local");
        _fakeAccountRepository.Stored.Add(account);

        var photo = await _fakeFilesClient.UploadAsync(
            FileFolders.ProfilePhotos,
            account.Id,
            "photo.jpg",
            new MemoryStream(SampleImages.Jpeg()),
            Cancellation);

        account.ReplacePhoto(photo.Id);

        await _fakeFilesClient.UploadAsync(
            FileFolders.DriverLicenses,
            account.Id,
            "license.pdf",
            new MemoryStream(SampleImages.Pdf()),
            Cancellation);

        return account;
    }

    [Fact]
    public async Task Handle_ShouldRemoveTheAccountAndAllItsFiles()
    {
        var account = await GivenAnAccountWithFilesAsync();

        await _deleteAccountCommandHandler.Handle(new DeleteAccountCommand(account.Id), Cancellation);

        _fakeAccountRepository.Stored.ShouldBeEmpty();
        _fakeFilesClient.Files.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenFilesIsDown_ShouldKeepTheAccountSoTheDeletionCanBeRepeated()
    {
        var account = await GivenAnAccountWithFilesAsync();
        _fakeFilesClient.IsUnavailable = true;

        await Should.ThrowAsync<DependencyUnavailableException>(
            async () => await _deleteAccountCommandHandler.Handle(new DeleteAccountCommand(account.Id), Cancellation));

        _fakeAccountRepository.Stored.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Handle_WhenTheAccountIsBlocked_ShouldRefuseAndKeepTheAccountAndItsFiles()
    {
        var account = await GivenAnAccountWithFilesAsync();
        account.Block("Unpaid fines", Guid.CreateVersion7(), new FakeTimeProvider());

        await Should.ThrowAsync<BusinessException>(
            async () => await _deleteAccountCommandHandler.Handle(new DeleteAccountCommand(account.Id), Cancellation));

        _fakeAccountRepository.Stored.ShouldHaveSingleItem();
        _fakeFilesClient.Files.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Handle_WhenTheAccountDoesNotExist_ShouldThrowNotFound() =>
        await Should.ThrowAsync<EntityNotFoundException>(
            async () => await _deleteAccountCommandHandler.Handle(new DeleteAccountCommand(Guid.CreateVersion7()), Cancellation));
}
