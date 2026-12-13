using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Rotamo.Accounts.Application.Commands.UnblockAccount;
using Rotamo.Accounts.Application.Options;
using Rotamo.Accounts.Application.Services;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Domain.Enums;
using Rotamo.Accounts.UnitTests.Fakes;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Accounts.UnitTests.Commands;

public sealed class UnblockAccountCommandHandlerTests
{
    private readonly FakeAccountRepository _fakeAccountRepository = new();
    private readonly FakeAccountStatusChangeRepository _fakeAccountStatusChangeRepository = new();
    private readonly UnblockAccountCommandHandler _unblockAccountCommandHandler;
    private readonly FakeTimeProvider _timeProvider = new();
    private readonly Guid _operatorId = Guid.CreateVersion7();

    public UnblockAccountCommandHandlerTests()
    {
        var photoService = new PhotoService(
            new FakeStorageProvider(),
            MsOptions.Create(new PhotoOptions()),
            NullLogger<PhotoService>.Instance);

        _unblockAccountCommandHandler = new UnblockAccountCommandHandler(
            _fakeAccountRepository,
            _fakeAccountStatusChangeRepository,
            photoService,
            _timeProvider);
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_ShouldActivateTheAccountAndAddTheHistoryEntry()
    {
        var account = Account.Register(Guid.CreateVersion7(), "Ana Souza", "ana@demo.rotamo.local");
        account.Block("Unpaid fines", _operatorId, _timeProvider);
        _fakeAccountRepository.Stored.Add(account);

        var result = await _unblockAccountCommandHandler.Handle(
            new UnblockAccountCommand(account.Id, _operatorId),
            Cancellation);

        result.Status.ShouldBe(AccountStatus.Active);
        var statusChange = _fakeAccountStatusChangeRepository.Stored.ShouldHaveSingleItem();
        statusChange.Action.ShouldBe(AccountStatusAction.Unblocked);
        statusChange.OperatorId.ShouldBe(_operatorId);
    }

    [Fact]
    public async Task Handle_WhenTheAccountIsNotBlocked_ShouldRefuseAndAddNoEntry()
    {
        var account = Account.Register(Guid.CreateVersion7(), "Ana Souza", "ana@demo.rotamo.local");
        _fakeAccountRepository.Stored.Add(account);

        await Should.ThrowAsync<BusinessException>(
            async () => await _unblockAccountCommandHandler.Handle(
                new UnblockAccountCommand(account.Id, _operatorId),
                Cancellation));

        _fakeAccountStatusChangeRepository.Stored.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenTheAccountDoesNotExist_ShouldThrowNotFound() =>
        await Should.ThrowAsync<EntityNotFoundException>(
            async () => await _unblockAccountCommandHandler.Handle(
                new UnblockAccountCommand(Guid.CreateVersion7(), _operatorId),
                Cancellation));
}
