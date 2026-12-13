using Microsoft.Extensions.Time.Testing;
using Rotamo.Accounts.Application.Queries.ListAccountStatusChanges;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Domain.Enums;
using Rotamo.Accounts.UnitTests.Fakes;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Queries;

public sealed class ListAccountStatusChangesQueryHandlerTests
{
    private readonly FakeAccountRepository _fakeAccountRepository = new();
    private readonly FakeAccountStatusChangeRepository _fakeAccountStatusChangeRepository = new();
    private readonly ListAccountStatusChangesQueryHandler _handler;
    private readonly FakeTimeProvider _timeProvider = new();
    private readonly Account _account = Account.Register(Guid.CreateVersion7(), "Ana Souza", "ana@demo.rotamo.local");

    public ListAccountStatusChangesQueryHandlerTests()
    {
        _fakeAccountRepository.Stored.Add(_account);
        _handler = new ListAccountStatusChangesQueryHandler(_fakeAccountRepository, _fakeAccountStatusChangeRepository);
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_ShouldReturnTheRequestedPageMostRecentFirst()
    {
        var operatorId = Guid.CreateVersion7();
        _fakeAccountStatusChangeRepository.Add(_account.Block("Unpaid fines", operatorId, _timeProvider));
        _timeProvider.Advance(TimeSpan.FromMinutes(1));
        _fakeAccountStatusChangeRepository.Add(_account.Unblock(operatorId, _timeProvider));

        var result = await _handler.Handle(new ListAccountStatusChangesQuery(_account.Id, 1, 1), Cancellation);

        result.TotalCount.ShouldBe(2);
        result.Items.ShouldHaveSingleItem().Action.ShouldBe(AccountStatusAction.Unblocked);
    }

    [Fact]
    public async Task Handle_WhenTheAccountDoesNotExist_ShouldThrowNotFound() =>
        await Should.ThrowAsync<EntityNotFoundException>(
            async () => await _handler.Handle(new ListAccountStatusChangesQuery(Guid.CreateVersion7(), 1, 20), Cancellation));
}
