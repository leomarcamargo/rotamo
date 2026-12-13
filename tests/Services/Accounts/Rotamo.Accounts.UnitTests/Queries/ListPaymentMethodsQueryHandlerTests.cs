using Microsoft.Extensions.Time.Testing;
using Rotamo.Accounts.Application.Queries.ListPaymentMethods;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.UnitTests.Fakes;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Queries;

public sealed class ListPaymentMethodsQueryHandlerTests
{
    private readonly FakeAccountRepository _fakeAccountRepository = new();
    private readonly FakePaymentMethodRepository _fakePaymentMethodRepository = new();
    private readonly ListPaymentMethodsQueryHandler _handler;
    private readonly Account _account = Account.Register(Guid.CreateVersion7(), "Ana Souza", "ana@demo.rotamo.local");

    public ListPaymentMethodsQueryHandlerTests()
    {
        _fakeAccountRepository.Stored.Add(_account);
        _handler = new ListPaymentMethodsQueryHandler(_fakeAccountRepository, _fakePaymentMethodRepository);
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_ShouldReturnThePaymentMethodsOfTheAccount()
    {
        _fakePaymentMethodRepository.Stored.Add(PaymentMethod.Create(_account.Id, "tok_visa_4242", "Visa", "4242", true, new FakeTimeProvider()));

        var result = await _handler.Handle(new ListPaymentMethodsQuery(_account.Id), Cancellation);

        var item = result.ShouldHaveSingleItem();
        item.Brand.ShouldBe("Visa");
        item.IsDefault.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_WhenTheAccountDoesNotExist_ShouldThrowNotFound() =>
        await Should.ThrowAsync<EntityNotFoundException>(
            async () => await _handler.Handle(new ListPaymentMethodsQuery(Guid.CreateVersion7()), Cancellation));
}
