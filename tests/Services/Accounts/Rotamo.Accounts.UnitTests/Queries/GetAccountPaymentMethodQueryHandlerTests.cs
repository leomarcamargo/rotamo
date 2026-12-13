using Microsoft.Extensions.Time.Testing;
using Rotamo.Accounts.Application.Queries.GetAccountPaymentMethod;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.UnitTests.Fakes;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Queries;

public sealed class GetAccountPaymentMethodQueryHandlerTests
{
    private readonly FakePaymentMethodRepository _fakePaymentMethodRepository = new();
    private readonly GetAccountPaymentMethodQueryHandler _handler;
    private readonly FakeTimeProvider _timeProvider = new();
    private readonly Guid _accountId = Guid.CreateVersion7();

    public GetAccountPaymentMethodQueryHandlerTests() =>
        _handler = new GetAccountPaymentMethodQueryHandler(_fakePaymentMethodRepository);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_ShouldReturnTheDefaultOneWithItsToken()
    {
        _fakePaymentMethodRepository.Stored.Add(PaymentMethod.Create(_accountId, "tok_master_5100", "Mastercard", "5100", false, _timeProvider));
        _fakePaymentMethodRepository.Stored.Add(PaymentMethod.Create(_accountId, "tok_visa_4242", "Visa", "4242", true, _timeProvider));

        var result = await _handler.Handle(new GetAccountPaymentMethodQuery(_accountId), Cancellation);

        result.Token.ShouldBe("tok_visa_4242");
        result.AccountId.ShouldBe(_accountId);
    }

    [Fact]
    public async Task Handle_WhenTheAccountHasNone_ShouldThrowNotFound() =>
        await Should.ThrowAsync<EntityNotFoundException>(
            async () => await _handler.Handle(new GetAccountPaymentMethodQuery(_accountId), Cancellation));
}
