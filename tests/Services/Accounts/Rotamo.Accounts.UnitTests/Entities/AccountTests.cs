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
    private readonly Guid _operatorId = Guid.CreateVersion7();

    private static Account NewAccount() => Account.Register(Guid.CreateVersion7(), "Ana Souza", "ana@demo.rotamo.local");

    [Fact]
    public void Register_ShouldCreateAnActiveAccountWithoutLicenceOrPhoto()
    {
        var id = Guid.CreateVersion7();

        var account = Account.Register(id, "  Ana Souza ", " ana@demo.rotamo.local ");

        account.Id.ShouldBe(id);
        account.Name.ShouldBe("Ana Souza");
        account.Email.ShouldBe("ana@demo.rotamo.local");
        account.Status.ShouldBe(AccountStatus.Active);
        account.DriverLicense.ShouldBeNull();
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
        account.Block("Unpaid fines", _operatorId, _timeProvider);

        Should.Throw<BusinessException>(account.EnsureCanBeDeleted);
    }

    [Fact]
    public void Block_ShouldBlockTheAccountAndRecordWhoWhyAndWhen()
    {
        var account = NewAccount();

        var statusChange = account.Block("  Unpaid fines ", _operatorId, _timeProvider);

        account.Status.ShouldBe(AccountStatus.Blocked);
        statusChange.AccountId.ShouldBe(account.Id);
        statusChange.Action.ShouldBe(AccountStatusAction.Blocked);
        statusChange.Reason.ShouldBe("Unpaid fines");
        statusChange.OperatorId.ShouldBe(_operatorId);
        statusChange.OccurredAt.ShouldBe(_now);
    }

    [Fact]
    public void Block_WhenTheAccountIsAlreadyBlocked_ShouldRefuse()
    {
        var account = NewAccount();
        account.Block("Unpaid fines", _operatorId, _timeProvider);

        Should.Throw<BusinessException>(() => account.Block("Again", _operatorId, _timeProvider));
    }

    [Fact]
    public void Block_WhenTheReasonIsBlank_ShouldThrow()
    {
        var account = NewAccount();

        Should.Throw<ArgumentException>(() => account.Block(" ", _operatorId, _timeProvider));
    }

    [Fact]
    public void Unblock_ShouldActivateTheAccountAndRecordWhoAndWhen()
    {
        var account = NewAccount();
        account.Block("Unpaid fines", _operatorId, _timeProvider);
        var otherOperatorId = Guid.CreateVersion7();

        var statusChange = account.Unblock(otherOperatorId, _timeProvider);

        account.Status.ShouldBe(AccountStatus.Active);
        statusChange.Action.ShouldBe(AccountStatusAction.Unblocked);
        statusChange.Reason.ShouldBeNull();
        statusChange.OperatorId.ShouldBe(otherOperatorId);
        statusChange.OccurredAt.ShouldBe(_now);
    }

    [Fact]
    public void Unblock_WhenTheAccountIsNotBlocked_ShouldRefuse()
    {
        var account = NewAccount();

        Should.Throw<BusinessException>(() => account.Unblock(_operatorId, _timeProvider));
    }

    [Fact]
    public void Block_WhenCalledAfterUnblock_ShouldProduceThreeDistinctEntries()
    {
        var account = NewAccount();

        var first = account.Block("Unpaid fines", _operatorId, _timeProvider);
        var second = account.Unblock(_operatorId, _timeProvider);
        var third = account.Block("Unpaid again", _operatorId, _timeProvider);

        new[] { first.Id, second.Id, third.Id }.Distinct().Count().ShouldBe(3);
        new[] { first.Action, second.Action, third.Action }
            .ShouldBe([AccountStatusAction.Blocked, AccountStatusAction.Unblocked, AccountStatusAction.Blocked]);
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
