using Microsoft.Extensions.Time.Testing;
using Rotamo.Accounts.Application.Commands.AddPaymentMethod;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.UnitTests.Fakes;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Commands;

public sealed class AddPaymentMethodCommandHandlerTests
{
    private readonly FakeAccountRepository _fakeAccountRepository = new();
    private readonly FakePaymentMethodRepository _fakePaymentMethodRepository = new();
    private readonly AddPaymentMethodCommandHandler _addPaymentMethodCommandHandler;
    private readonly Account _account = Account.Register(Guid.CreateVersion7(), "Ana Souza", "ana@demo.rotamo.local");

    public AddPaymentMethodCommandHandlerTests()
    {
        _fakeAccountRepository.Stored.Add(_account);
        _addPaymentMethodCommandHandler = new AddPaymentMethodCommandHandler(
            _fakeAccountRepository,
            _fakePaymentMethodRepository,
            new FakeTimeProvider());
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_WhenItIsTheFirst_ShouldMakeItTheDefault()
    {
        var result = await _addPaymentMethodCommandHandler.Handle(
            new AddPaymentMethodCommand(_account.Id, "tok_visa_4242", "Visa", "4242"),
            Cancellation);

        result.IsDefault.ShouldBeTrue();
        _fakePaymentMethodRepository.Stored.ShouldHaveSingleItem().Token.ShouldBe("tok_visa_4242");
    }

    [Fact]
    public async Task Handle_WhenTheAccountAlreadyHasOne_ShouldKeepTheDefaultAsItIs()
    {
        await _addPaymentMethodCommandHandler.Handle(
            new AddPaymentMethodCommand(_account.Id, "tok_visa_4242", "Visa", "4242"),
            Cancellation);

        var second = await _addPaymentMethodCommandHandler.Handle(
            new AddPaymentMethodCommand(_account.Id, "tok_master_5100", "Mastercard", "5100"),
            Cancellation);

        second.IsDefault.ShouldBeFalse();
        _fakePaymentMethodRepository.Stored.Count(paymentMethod => paymentMethod.IsDefault).ShouldBe(1);
    }

    [Fact]
    public async Task Handle_WhenTheAccountDoesNotExist_ShouldThrowNotFound()
    {
        await Should.ThrowAsync<EntityNotFoundException>(
            async () => await _addPaymentMethodCommandHandler.Handle(
                new AddPaymentMethodCommand(Guid.CreateVersion7(), "tok_visa_4242", "Visa", "4242"),
                Cancellation));

        _fakePaymentMethodRepository.Stored.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenTheTokenWasAlreadyAdded_ShouldThrowBusinessException()
    {
        await _addPaymentMethodCommandHandler.Handle(
            new AddPaymentMethodCommand(_account.Id, "tok_visa_4242", "Visa", "4242"),
            Cancellation);

        await Should.ThrowAsync<BusinessException>(
            async () => await _addPaymentMethodCommandHandler.Handle(
                new AddPaymentMethodCommand(_account.Id, "tok_visa_4242", "Visa", "4242"),
                Cancellation));

        _fakePaymentMethodRepository.Stored.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Handle_WhenTheAccountHoldsTheMaximum_ShouldThrowBusinessException()
    {
        for (var index = 0; index < PaymentMethod.MaximumPerAccount; index++)
        {
            await _addPaymentMethodCommandHandler.Handle(
                new AddPaymentMethodCommand(_account.Id, $"tok_visa_424{index}", "Visa", "4242"),
                Cancellation);
        }

        await Should.ThrowAsync<BusinessException>(
            async () => await _addPaymentMethodCommandHandler.Handle(
                new AddPaymentMethodCommand(_account.Id, "tok_visa_9999", "Visa", "9999"),
                Cancellation));

        _fakePaymentMethodRepository.Stored.Count.ShouldBe(PaymentMethod.MaximumPerAccount);
    }
}
