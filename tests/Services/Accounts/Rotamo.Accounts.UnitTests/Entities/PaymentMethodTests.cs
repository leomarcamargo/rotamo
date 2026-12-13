using Microsoft.Extensions.Time.Testing;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Entities;

public sealed class PaymentMethodTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _timeProvider = new(_now);
    private readonly Guid _accountId = Guid.CreateVersion7();

    [Fact]
    public void Create_ShouldKeepTheTokenAndWhatIsNeededToShowIt()
    {
        var paymentMethod = PaymentMethod.Create(_accountId, "tok_visa_4242", " Visa ", "4242", true, _timeProvider);

        paymentMethod.Id.ShouldNotBe(Guid.Empty);
        paymentMethod.AccountId.ShouldBe(_accountId);
        paymentMethod.Token.ShouldBe("tok_visa_4242");
        paymentMethod.Brand.ShouldBe("Visa");
        paymentMethod.LastFour.ShouldBe("4242");
        paymentMethod.IsDefault.ShouldBeTrue();
        paymentMethod.AddedAt.ShouldBe(_now);
    }

    [Fact]
    public void Create_WhenItIsNotTheDefault_ShouldKeepItSo()
    {
        var paymentMethod = PaymentMethod.Create(_accountId, "tok_visa_4242", "Visa", "4242", false, _timeProvider);

        paymentMethod.IsDefault.ShouldBeFalse();
    }

    [Fact]
    public void Create_WhenTheTokenIsNotFromTheGateway_ShouldRefuse() =>
        Should.Throw<BusinessException>(
            () => PaymentMethod.Create(_accountId, "4242424242424242", "Visa", "4242", true, _timeProvider));

    [Theory]
    [InlineData("424")]
    [InlineData("42424")]
    [InlineData("42a2")]
    public void Create_WhenTheLastDigitsAreNotFour_ShouldRefuse(string lastFour) =>
        Should.Throw<BusinessException>(
            () => PaymentMethod.Create(_accountId, "tok_visa_4242", "Visa", lastFour, true, _timeProvider));

    [Fact]
    public void Create_WhenThereIsNoAccount_ShouldThrow() =>
        Should.Throw<ArgumentException>(
            () => PaymentMethod.Create(Guid.Empty, "tok_visa_4242", "Visa", "4242", true, _timeProvider));
}
