using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Rotamo.Accounts.Application.Commands.DeleteAccount;
using Rotamo.Accounts.Application.Options;
using Rotamo.Accounts.Application.Services;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.UnitTests.Fakes;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Accounts.UnitTests.Commands;

public sealed class DeleteAccountCommandHandlerTests
{
    private readonly FakeAccountRepository _fakeAccountRepository = new();
    private readonly FakeStorageProvider _fakeStorageProvider = new();
    private readonly DeleteAccountCommandHandler _deleteAccountCommandHandler;
    private readonly DateTimeOffset _now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    public DeleteAccountCommandHandlerTests()
    {
        var photoService = new PhotoService(
            _fakeStorageProvider,
            MsOptions.Create(new PhotoOptions()),
            NullLogger<PhotoService>.Instance);

        _deleteAccountCommandHandler = new DeleteAccountCommandHandler(_fakeAccountRepository, photoService);
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_ShouldRemoveTheAccountAndItsPhoto()
    {
        var account = Account.Register(Guid.CreateVersion7(), "Ana", "ana@demo.rotamo.local");
        account.ReplacePhoto(Guid.CreateVersion7(), "jpg");
        _fakeAccountRepository.Stored.Add(account);
        _fakeStorageProvider.Add("profile-photos", account.PhotoBlobName!, _now);

        await _deleteAccountCommandHandler.Handle(new DeleteAccountCommand(account.Id), Cancellation);

        _fakeAccountRepository.Stored.ShouldBeEmpty();
        _fakeStorageProvider.NamesIn("profile-photos").ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenTheAccountCannotBeRemoved_ShouldKeepThePhoto()
    {
        var account = Account.Register(Guid.CreateVersion7(), "Ana", "ana@demo.rotamo.local");
        account.ReplacePhoto(Guid.CreateVersion7(), "jpg");
        _fakeAccountRepository.Stored.Add(account);
        _fakeStorageProvider.Add("profile-photos", account.PhotoBlobName!, _now);
        _fakeAccountRepository.SaveFailure = new BusinessException("The account was changed by another request. Try again");

        await Should.ThrowAsync<BusinessException>(
            async () => await _deleteAccountCommandHandler.Handle(new DeleteAccountCommand(account.Id), Cancellation));

        _fakeStorageProvider.NamesIn("profile-photos").ShouldBe([account.PhotoBlobName!]);
    }

    [Fact]
    public async Task Handle_WhenTheAccountIsBlocked_ShouldRefuseAndKeepTheAccountAndItsPhoto()
    {
        var account = Account.Register(Guid.CreateVersion7(), "Ana", "ana@demo.rotamo.local");
        account.ReplacePhoto(Guid.CreateVersion7(), "jpg");
        account.Block("Unpaid fines", Guid.CreateVersion7(), new FakeTimeProvider());
        _fakeAccountRepository.Stored.Add(account);
        _fakeStorageProvider.Add("profile-photos", account.PhotoBlobName!, _now);

        await Should.ThrowAsync<BusinessException>(
            async () => await _deleteAccountCommandHandler.Handle(new DeleteAccountCommand(account.Id), Cancellation));

        _fakeAccountRepository.Stored.ShouldHaveSingleItem();
        _fakeStorageProvider.NamesIn("profile-photos").ShouldBe([account.PhotoBlobName!]);
    }

    [Fact]
    public async Task Handle_WhenTheAccountDoesNotExist_ShouldThrowNotFound() =>
        await Should.ThrowAsync<EntityNotFoundException>(
            async () => await _deleteAccountCommandHandler.Handle(new DeleteAccountCommand(Guid.CreateVersion7()), Cancellation));
}
