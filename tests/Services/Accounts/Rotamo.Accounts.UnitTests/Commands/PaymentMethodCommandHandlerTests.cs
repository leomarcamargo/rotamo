using Microsoft.Extensions.Time.Testing;
using Rotamo.Accounts.Application.Commands.RemovePaymentMethod;
using Rotamo.Accounts.Application.Commands.SetDefaultPaymentMethod;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.UnitTests.Fakes;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Commands;

public sealed class PaymentMethodCommandHandlerTests
{
    private readonly FakePaymentMethodRepository _fakePaymentMethodRepository = new();
    private readonly Guid _accountId = Guid.CreateVersion7();
    private readonly PaymentMethod _paymentMethod;

    public PaymentMethodCommandHandlerTests()
    {
        _paymentMethod = PaymentMethod.Create(_accountId, "tok_visa_4242", "Visa", "4242", true, new FakeTimeProvider());
        _fakePaymentMethodRepository.Stored.Add(_paymentMethod);
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SetDefault_WhenTheAccountHasThePaymentMethod_ShouldSucceed()
    {
        var handler = new SetDefaultPaymentMethodCommandHandler(_fakePaymentMethodRepository);

        await Should.NotThrowAsync(
            async () => await handler.Handle(new SetDefaultPaymentMethodCommand(_accountId, _paymentMethod.Id), Cancellation));
    }

    [Fact]
    public async Task SetDefault_WhenThePaymentMethodBelongsToAnotherAccount_ShouldThrowNotFound()
    {
        var handler = new SetDefaultPaymentMethodCommandHandler(_fakePaymentMethodRepository);

        await Should.ThrowAsync<EntityNotFoundException>(
            async () => await handler.Handle(
                new SetDefaultPaymentMethodCommand(Guid.CreateVersion7(), _paymentMethod.Id),
                Cancellation));
    }

    [Fact]
    public async Task Remove_WhenTheAccountHasThePaymentMethod_ShouldRemoveIt()
    {
        var handler = new RemovePaymentMethodCommandHandler(_fakePaymentMethodRepository);

        await handler.Handle(new RemovePaymentMethodCommand(_accountId, _paymentMethod.Id), Cancellation);

        _fakePaymentMethodRepository.Stored.ShouldBeEmpty();
    }

    [Fact]
    public async Task Remove_WhenThePaymentMethodDoesNotExist_ShouldThrowNotFound()
    {
        var handler = new RemovePaymentMethodCommandHandler(_fakePaymentMethodRepository);

        await Should.ThrowAsync<EntityNotFoundException>(
            async () => await handler.Handle(new RemovePaymentMethodCommand(_accountId, Guid.CreateVersion7()), Cancellation));
    }
}
