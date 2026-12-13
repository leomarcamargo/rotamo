using FluentValidation;
using Rotamo.Accounts.Application.Constants;

namespace Rotamo.Accounts.Application.Commands.SubmitDriverLicense;

/// <summary>
/// The input rules of <see cref="SubmitDriverLicenseCommand"/>. Whether the number, the category and the date are
/// acceptable is the verification of the document, which refuses it instead of failing the request.
/// </summary>
public sealed class SubmitDriverLicenseCommandValidator : AbstractValidator<SubmitDriverLicenseCommand>
{
    /// <summary>Declares the rules.</summary>
    public SubmitDriverLicenseCommandValidator()
    {
        RuleFor(command => command.AccountId).NotEmpty();
        RuleFor(command => command.Number).NotEmpty().MaximumLength(32);
        RuleFor(command => command.Category).NotEmpty().MaximumLength(2);
        RuleFor(command => command.ExpiresOn).NotEqual(default(DateOnly)).WithMessage("The expiry date is required");

        When(command => command.Scan is not null, () =>
        {
            RuleFor(command => command.ScanFileName).NotEmpty().MaximumLength(255);
            RuleFor(command => command.ScanLength)
                .GreaterThan(0).WithMessage("The scan is empty")
                .LessThanOrEqualTo(UploadLimits.DriverLicenseScanBytes).WithMessage($"The scan must be at most {UploadLimits.DriverLicenseScanBytes} bytes");
        });
    }
}
