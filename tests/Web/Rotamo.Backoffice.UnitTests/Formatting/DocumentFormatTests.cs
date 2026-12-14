using Rotamo.Backoffice.ApiClients.Models;
using Rotamo.Backoffice.Formatting;
using Shouldly;

namespace Rotamo.Backoffice.UnitTests.Formatting;

public sealed class DocumentFormatTests
{
    private static readonly DateOnly _today = new(2026, 12, 14);

    [Fact]
    public void TypeName_WhenItIsADriverLicence_ShouldReadAsWords()
    {
        DocumentFormat.TypeName("DriverLicense").ShouldBe("Driver licence");
    }

    [Fact]
    public void TypeName_WhenTheTypeIsUnknown_ShouldSplitItIntoWords()
    {
        DocumentFormat.TypeName("ProofOfAddress").ShouldBe("Proof of address");
    }

    [Fact]
    public void Fields_ShouldLabelTheParametersOfADriverLicence()
    {
        var document = NewDocument(new Dictionary<string, string>
        {
            ["DriverLicenseCategory"] = "B",
            ["DriverLicenseExpirationDate"] = "2030-12-31",
        });

        var fields = DocumentFormat.Fields(document, _today);

        fields.ShouldBe(
        [
            new DocumentField("Category", "B", IsWarning: false),
            new DocumentField("Valid until", "31 Dec 2030", IsWarning: false),
        ]);
    }

    [Fact]
    public void Fields_WhenTheLicenceExpired_ShouldWarn()
    {
        var document = NewDocument(new Dictionary<string, string> { ["DriverLicenseExpirationDate"] = "2026-12-13" });

        var field = DocumentFormat.Fields(document, _today).ShouldHaveSingleItem();

        field.Value.ShouldBe("13 Dec 2026 (expired)");
        field.IsWarning.ShouldBeTrue();
    }

    [Fact]
    public void Fields_WhenTheLicenceExpiresToday_ShouldNotWarn()
    {
        var document = NewDocument(new Dictionary<string, string> { ["DriverLicenseExpirationDate"] = "2026-12-14" });

        DocumentFormat.Fields(document, _today).ShouldHaveSingleItem().IsWarning.ShouldBeFalse();
    }

    [Fact]
    public void Fields_WhenAParameterIsUnknown_ShouldStillShowIt()
    {
        var document = NewDocument(new Dictionary<string, string> { ["IssuingState"] = "SP" });

        DocumentFormat.Fields(document, _today).ShouldHaveSingleItem().ShouldBe(new DocumentField("Issuing state", "SP", IsWarning: false));
    }

    private static DocumentResponse NewDocument(Dictionary<string, string> parameters) =>
        new(Guid.CreateVersion7(), "DriverLicense", "********901", parameters, HasScan: false, ScanUrl: null, IsCurrent: true, DateTimeOffset.UnixEpoch);
}
