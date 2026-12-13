using Rotamo.Accounts.Application.Commands.SubmitDriverLicense;
using Rotamo.Accounts.Application.Constants;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Commands;

public sealed class SubmitDriverLicenseCommandValidatorTests
{
    private readonly SubmitDriverLicenseCommandValidator _submitDriverLicenseCommandValidator = new();

    private static SubmitDriverLicenseCommand CommandWithScan(long length) =>
        new(Guid.CreateVersion7(), "12345678901", "B", new DateOnly(2030, 1, 31), Stream.Null, length, "license.pdf");

    [Fact]
    public void Validate_WhenThereIsNoScan_ShouldPass()
    {
        var command = new SubmitDriverLicenseCommand(Guid.CreateVersion7(), "12345678901", "B", new DateOnly(2030, 1, 31), null, 0, null);

        _submitDriverLicenseCommandValidator.Validate(command).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(UploadLimits.DriverLicenseScanBytes)]
    public void Validate_WhenTheScanIsWithinTheLimit_ShouldPass(long length) =>
        _submitDriverLicenseCommandValidator.Validate(CommandWithScan(length)).IsValid.ShouldBeTrue();

    [Theory]
    [InlineData(0)]
    [InlineData(UploadLimits.DriverLicenseScanBytes + 1)]
    public void Validate_WhenTheScanIsEmptyOrTooLarge_ShouldFailOnTheLength(long length)
    {
        var result = _submitDriverLicenseCommandValidator.Validate(CommandWithScan(length));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe(nameof(SubmitDriverLicenseCommand.ScanLength));
    }

    [Fact]
    public void Validate_WhenTheNumberIsBlank_ShouldFailOnTheNumber()
    {
        var command = new SubmitDriverLicenseCommand(Guid.CreateVersion7(), " ", "B", new DateOnly(2030, 1, 31), null, 0, null);

        _submitDriverLicenseCommandValidator.Validate(command).Errors
            .ShouldHaveSingleItem().PropertyName.ShouldBe(nameof(SubmitDriverLicenseCommand.Number));
    }
}
