using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Rotamo.Accounts.Application.Commands.BlockAccount;
using Rotamo.Accounts.Application.Options;
using Rotamo.Accounts.Application.Services;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Domain.Enums;
using Rotamo.Accounts.UnitTests.Fakes;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Accounts.UnitTests.Commands;

public sealed class BlockAccountCommandHandlerTests
{
    private readonly FakeAccountRepository _fakeAccountRepository = new();
    private readonly FakeAccountStatusChangeRepository _fakeAccountStatusChangeRepository = new();
    private readonly BlockAccountCommandHandler _blockAccountCommandHandler;
    private readonly Guid _operatorId = Guid.CreateVersion7();

    public BlockAccountCommandHandlerTests()
    {
        var photoService = new PhotoService(
            new FakeStorageProvider(),
            MsOptions.Create(new PhotoOptions()),
            NullLogger<PhotoService>.Instance);

        _blockAccountCommandHandler = new BlockAccountCommandHandler(
            _fakeAccountRepository,
            _fakeAccountStatusChangeRepository,
            photoService,
            new FakeTimeProvider());
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_ShouldBlockTheAccountAndAddTheHistoryEntry()
    {
        var account = Account.Register(Guid.CreateVersion7(), "Ana Souza", "ana@demo.rotamo.local");
        _fakeAccountRepository.Stored.Add(account);

        var result = await _blockAccountCommandHandler.Handle(
            new BlockAccountCommand(account.Id, _operatorId, "Unpaid fines"),
            Cancellation);

        result.Status.ShouldBe(AccountStatus.Blocked);
        var statusChange = _fakeAccountStatusChangeRepository.Stored.ShouldHaveSingleItem();
        statusChange.AccountId.ShouldBe(account.Id);
        statusChange.OperatorId.ShouldBe(_operatorId);
        statusChange.Reason.ShouldBe("Unpaid fines");
    }

    [Fact]
    public async Task Handle_WhenTheSaveFails_ShouldPropagateTheFailure()
    {
        var account = Account.Register(Guid.CreateVersion7(), "Ana Souza", "ana@demo.rotamo.local");
        _fakeAccountRepository.Stored.Add(account);
        _fakeAccountRepository.SaveFailure = new BusinessException("The account was changed by another request. Try again");

        await Should.ThrowAsync<BusinessException>(
            async () => await _blockAccountCommandHandler.Handle(
                new BlockAccountCommand(account.Id, _operatorId, "Unpaid fines"),
                Cancellation));
    }

    [Fact]
    public async Task Handle_WhenTheAccountDoesNotExist_ShouldThrowNotFound()
    {
        await Should.ThrowAsync<EntityNotFoundException>(
            async () => await _blockAccountCommandHandler.Handle(
                new BlockAccountCommand(Guid.CreateVersion7(), _operatorId, "Unpaid fines"),
                Cancellation));

        _fakeAccountStatusChangeRepository.Stored.ShouldBeEmpty();
    }
}
