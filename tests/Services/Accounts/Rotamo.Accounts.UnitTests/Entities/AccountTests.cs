using Microsoft.Extensions.Time.Testing;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Domain.Enums;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Entities;

public sealed class AccountTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _timeProvider = new(_now);

    private static Account NewAccount() => Account.Register(Guid.CreateVersion7(), "Ana Souza", "ana@demo.rotamo.local");

    [Fact]
    public void Register_ShouldCreateAnActiveAccountWithoutLicencePaymentOrPhoto()
    {
        var id = Guid.CreateVersion7();

        var account = Account.Register(id, "  Ana Souza ", " ana@demo.rotamo.local ");

        account.Id.ShouldBe(id);
        account.Name.ShouldBe("Ana Souza");
        account.Email.ShouldBe("ana@demo.rotamo.local");
        account.Status.ShouldBe(AccountStatus.Active);
        account.DriverLicense.ShouldBeNull();
        account.PaymentMethod.ShouldBeNull();
        account.PhotoBlobName.ShouldBeNull();
    }

    [Fact]
    public void Register_WhenTheIdIsEmpty_ShouldThrow() =>
        Should.Throw<ArgumentException>(() => Account.Register(Guid.Empty, "Ana", "ana@demo.rotamo.local"));

    [Theory]
    [InlineData("", "ana@demo.rotamo.local")]
    [InlineData("Ana", " ")]
    public void Register_WhenTheNameOrTheEmailIsBlank_ShouldThrow(
        string name,
        string email) =>
        Should.Throw<ArgumentException>(() => Account.Register(Guid.CreateVersion7(), name, email));

    [Fact]
    public void UpdateProfile_ShouldChangeTheNameAndThePhone()
    {
        var account = NewAccount();

        account.UpdateProfile(" Ana Maria ", " +55 11 91234-5678 ");

        account.Name.ShouldBe("Ana Maria");
        account.PhoneNumber.ShouldBe("+55 11 91234-5678");
    }

    [Fact]
    public void UpdateProfile_WhenThePhoneIsBlank_ShouldRemoveIt()
    {
        var account = NewAccount();
        account.UpdateProfile("Ana", "11912345678");

        account.UpdateProfile("Ana", " ");

        account.PhoneNumber.ShouldBeNull();
    }

    [Fact]
    public void CompleteDriverLicense_ShouldKeepTheLicenceWithTheCategoryInUpperCase()
    {
        var account = NewAccount();

        account.CompleteDriverLicense("12345678901", " ab ", new DateOnly(2030, 1, 31), _timeProvider);

        var license = account.DriverLicense.ShouldNotBeNull();
        license.Number.ShouldBe("12345678901");
        license.Category.ShouldBe("AB");
        license.ExpiresOn.ShouldBe(new DateOnly(2030, 1, 31));
        license.VerifiedAt.ShouldBe(_now);
    }

    [Fact]
    public void CompleteDriverLicense_WhenItExpiresToday_ShouldAcceptIt()
    {
        var account = NewAccount();

        account.CompleteDriverLicense("12345678901", "B", new DateOnly(2026, 12, 12), _timeProvider);

        account.DriverLicense.ShouldNotBeNull();
    }

    [Theory]
    [InlineData("1234567890")]
    [InlineData("123456789012")]
    [InlineData("1234567890a")]
    public void CompleteDriverLicense_WhenTheNumberIsNotElevenDigits_ShouldRefuse(string number)
    {
        var account = NewAccount();

        Should.Throw<BusinessException>(() => account.CompleteDriverLicense(number, "B", new DateOnly(2030, 1, 1), _timeProvider));

        account.DriverLicense.ShouldBeNull();
    }

    [Fact]
    public void CompleteDriverLicense_WhenTheCategoryIsUnknown_ShouldRefuse()
    {
        var account = NewAccount();

        Should.Throw<BusinessException>(() => account.CompleteDriverLicense("12345678901", "Z", new DateOnly(2030, 1, 1), _timeProvider));
    }

    [Fact]
    public void CompleteDriverLicense_WhenItIsExpired_ShouldRefuse()
    {
        var account = NewAccount();

        Should.Throw<BusinessException>(() => account.CompleteDriverLicense("12345678901", "B", new DateOnly(2026, 12, 11), _timeProvider));
    }

    [Fact]
    public void CompleteDriverLicense_WhenItExpiresTodayInTheLocalZoneButItIsTomorrowInUtc_ShouldAcceptIt()
    {
        // 22:00 on January 31st in Brasilia is already February 1st in UTC.
        var brasilia = TimeZoneInfo.CreateCustomTimeZone("BRT", TimeSpan.FromHours(-3), "BRT", "BRT");
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2030, 2, 1, 1, 0, 0, TimeSpan.Zero));
        timeProvider.SetLocalTimeZone(brasilia);
        var account = NewAccount();

        account.CompleteDriverLicense("12345678901", "B", new DateOnly(2030, 1, 31), timeProvider);

        account.DriverLicense.ShouldNotBeNull();
    }

    [Fact]
    public void CompleteDriverLicense_WhenItExpiredYesterdayInTheLocalZone_ShouldRefuse()
    {
        var brasilia = TimeZoneInfo.CreateCustomTimeZone("BRT", TimeSpan.FromHours(-3), "BRT", "BRT");
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2030, 2, 1, 4, 0, 0, TimeSpan.Zero));
        timeProvider.SetLocalTimeZone(brasilia);
        var account = NewAccount();

        Should.Throw<BusinessException>(() => account.CompleteDriverLicense("12345678901", "B", new DateOnly(2030, 1, 30), timeProvider));
    }

    [Fact]
    public void ChangeEmail_ShouldTakeTheNewAddress()
    {
        var account = NewAccount();

        account.ChangeEmail("  ana.nova@demo.rotamo.local ");

        account.Email.ShouldBe("ana.nova@demo.rotamo.local");
    }

    [Fact]
    public void EnsureCanBeDeleted_WhenTheAccountIsActive_ShouldNotThrow()
    {
        var account = NewAccount();

        Should.NotThrow(account.EnsureCanBeDeleted);
    }

    [Fact]
    public void EnsureCanBeDeleted_WhenTheAccountIsBlocked_ShouldRefuse()
    {
        var account = NewAccount();
        account.Block("Unpaid fines", _timeProvider);

        Should.Throw<BusinessException>(account.EnsureCanBeDeleted);
    }

    [Fact]
    public void SetPaymentMethod_ShouldKeepTheTokenAndWhatIsNeededToShowIt()
    {
        var account = NewAccount();

        account.SetPaymentMethod("tok_visa_4242", " Visa ", "4242", _timeProvider);

        var paymentMethod = account.PaymentMethod.ShouldNotBeNull();
        paymentMethod.Token.ShouldBe("tok_visa_4242");
        paymentMethod.Brand.ShouldBe("Visa");
        paymentMethod.LastFour.ShouldBe("4242");
        paymentMethod.AddedAt.ShouldBe(_now);
    }

    [Fact]
    public void SetPaymentMethod_WhenTheTokenIsNotFromTheGateway_ShouldRefuse()
    {
        var account = NewAccount();

        Should.Throw<BusinessException>(() => account.SetPaymentMethod("4242424242424242", "Visa", "4242", _timeProvider));

        account.PaymentMethod.ShouldBeNull();
    }

    [Theory]
    [InlineData("424")]
    [InlineData("42424")]
    [InlineData("42a2")]
    public void SetPaymentMethod_WhenTheLastDigitsAreNotFour_ShouldRefuse(string lastFour)
    {
        var account = NewAccount();

        Should.Throw<BusinessException>(() => account.SetPaymentMethod("tok_visa_4242", "Visa", lastFour, _timeProvider));
    }

    [Fact]
    public void Block_ShouldBlockTheAccountWithTheReasonAndTheTime()
    {
        var account = NewAccount();

        account.Block("  Unpaid fines ", _timeProvider);

        account.Status.ShouldBe(AccountStatus.Blocked);
        account.BlockReason.ShouldBe("Unpaid fines");
        account.BlockedAt.ShouldBe(_now);
    }

    [Fact]
    public void Block_WhenTheAccountIsAlreadyBlocked_ShouldRefuse()
    {
        var account = NewAccount();
        account.Block("Unpaid fines", _timeProvider);

        Should.Throw<BusinessException>(() => account.Block("Again", _timeProvider));
    }

    [Fact]
    public void Block_WhenTheReasonIsBlank_ShouldThrow()
    {
        var account = NewAccount();

        Should.Throw<ArgumentException>(() => account.Block(" ", _timeProvider));
    }

    [Fact]
    public void Unblock_ShouldActivateTheAccountAndForgetTheBlock()
    {
        var account = NewAccount();
        account.Block("Unpaid fines", _timeProvider);

        account.Unblock();

        account.Status.ShouldBe(AccountStatus.Active);
        account.BlockReason.ShouldBeNull();
        account.BlockedAt.ShouldBeNull();
    }

    [Fact]
    public void Unblock_WhenTheAccountIsNotBlocked_ShouldRefuse()
    {
        var account = NewAccount();

        Should.Throw<BusinessException>(account.Unblock);
    }

    [Fact]
    public void ReplacePhoto_ShouldPointAtTheNewBlobAndReturnNothingTheFirstTime()
    {
        var account = NewAccount();
        var version = Guid.CreateVersion7();

        var previous = account.ReplacePhoto(version, "png");

        previous.ShouldBeNull();
        account.PhotoBlobName.ShouldBe($"{account.Id}/{version}.png");
    }

    [Fact]
    public void ReplacePhoto_WhenThereIsAPhoto_ShouldReturnTheBlobItReplaced()
    {
        var account = NewAccount();
        var first = Guid.CreateVersion7();
        account.ReplacePhoto(first, "jpg");

        var previous = account.ReplacePhoto(Guid.CreateVersion7(), "webp");

        previous.ShouldBe($"{account.Id}/{first}.jpg");
    }

    [Fact]
    public void ReplacePhoto_WhenTheVersionIsEmpty_ShouldThrow()
    {
        var account = NewAccount();

        Should.Throw<ArgumentException>(() => account.ReplacePhoto(Guid.Empty, "jpg"));
    }

    [Fact]
    public void RemovePhoto_ShouldReturnTheBlobAndClearTheReference()
    {
        var account = NewAccount();
        var version = Guid.CreateVersion7();
        account.ReplacePhoto(version, "jpg");

        var removed = account.RemovePhoto();

        removed.ShouldBe($"{account.Id}/{version}.jpg");
        account.PhotoBlobName.ShouldBeNull();
        account.RemovePhoto().ShouldBeNull();
    }
}
