using Microsoft.Extensions.Time.Testing;
using Rotamo.Accounts.Domain.Constants;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Domain.Enums;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Entities;

public sealed class DocumentTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _timeProvider = new(_now);
    private readonly Guid _accountId = Guid.CreateVersion7();

    private Document NewLicense(
        string number = "12345678901",
        string category = "B",
        DateOnly? expiresOn = null,
        Guid? fileId = null) =>
        Document.SubmitDriverLicense(_accountId, number, category, expiresOn ?? new DateOnly(2030, 1, 31), fileId, _timeProvider);

    [Fact]
    public void Create_ShouldKeepTheCommonFieldsAndTheParametersOfAnyKind()
    {
        var fileId = Guid.CreateVersion7();
        var parameters = new Dictionary<string, string> { ["Anything"] = "value" };

        var document = Document.Create(_accountId, DocumentType.DriverLicense, " 123 ", fileId, parameters, _timeProvider);

        document.AccountId.ShouldBe(_accountId);
        document.Number.ShouldBe("123");
        document.FileId.ShouldBe(fileId);
        document.SubmittedAt.ShouldBe(_now);
        document.IsCurrent.ShouldBeTrue();
        document.Parameters.ShouldHaveSingleItem().Key.ShouldBe("Anything");
        document.ParameterValue("Anything").ShouldBe("value");
    }

    [Fact]
    public void Create_WhenTheAccountIsEmpty_ShouldThrow() =>
        Should.Throw<ArgumentException>(
            () => Document.Create(Guid.Empty, DocumentType.DriverLicense, "123", null, new Dictionary<string, string>(), _timeProvider));

    [Fact]
    public void Create_WhenTheNumberIsBlank_ShouldThrow() =>
        Should.Throw<ArgumentException>(
            () => Document.Create(_accountId, DocumentType.DriverLicense, " ", null, new Dictionary<string, string>(), _timeProvider));

    [Fact]
    public void Create_WhenTheTypeIsUnknown_ShouldThrow() =>
        Should.Throw<ArgumentOutOfRangeException>(
            () => Document.Create(_accountId, (DocumentType)99, "123", null, new Dictionary<string, string>(), _timeProvider));

    [Fact]
    public void SubmitDriverLicense_ShouldKeepTheCategoryInUpperCaseAndTheExpirationDateAsParameters()
    {
        var fileId = Guid.CreateVersion7();

        var document = NewLicense(category: " ab ", fileId: fileId);

        document.Type.ShouldBe(DocumentType.DriverLicense);
        document.Number.ShouldBe("12345678901");
        document.FileId.ShouldBe(fileId);
        document.ParameterValue(DocumentParameterNames.DriverLicenseCategory).ShouldBe("AB");
        document.ParameterValue(DocumentParameterNames.DriverLicenseExpirationDate).ShouldBe("2030-01-31");
        document.IsCurrent.ShouldBeTrue();
    }

    [Fact]
    public void SubmitDriverLicense_WhenItExpiresToday_ShouldAcceptIt()
    {
        var document = NewLicense(expiresOn: new DateOnly(2026, 12, 12));

        document.ParameterValue(DocumentParameterNames.DriverLicenseExpirationDate).ShouldBe("2026-12-12");
    }

    [Theory]
    [InlineData("1234567890")]
    [InlineData("123456789012")]
    [InlineData("1234567890a")]
    public void SubmitDriverLicense_WhenTheNumberIsNotElevenDigits_ShouldRefuse(string number) =>
        Should.Throw<BusinessException>(() => NewLicense(number: number));

    [Fact]
    public void SubmitDriverLicense_WhenTheCategoryIsUnknown_ShouldRefuse() =>
        Should.Throw<BusinessException>(() => NewLicense(category: "Z"));

    [Fact]
    public void SubmitDriverLicense_WhenItIsExpired_ShouldRefuse() =>
        Should.Throw<BusinessException>(() => NewLicense(expiresOn: new DateOnly(2026, 12, 11)));

    [Fact]
    public void SubmitDriverLicense_WhenItExpiresTodayInTheLocalZoneButItIsTomorrowInUtc_ShouldAcceptIt()
    {
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 12, 12, 23, 0, 0, TimeSpan.Zero));
        timeProvider.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(-3), "test", "test"));

        var document = Document.SubmitDriverLicense(_accountId, "12345678901", "B", new DateOnly(2026, 12, 12), null, timeProvider);

        document.ShouldNotBeNull();
    }

    [Fact]
    public void SubmitDriverLicense_WhenItExpiredYesterdayInTheLocalZone_ShouldRefuse()
    {
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 12, 13, 1, 0, 0, TimeSpan.Zero));
        timeProvider.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(3), "test", "test"));

        Should.Throw<BusinessException>(
            () => Document.SubmitDriverLicense(_accountId, "12345678901", "B", new DateOnly(2026, 12, 12), null, timeProvider));
    }

    [Fact]
    public void ParameterValue_WhenTheDocumentDoesNotCarryIt_ShouldReturnNull() =>
        NewLicense().ParameterValue("Missing").ShouldBeNull();
}
