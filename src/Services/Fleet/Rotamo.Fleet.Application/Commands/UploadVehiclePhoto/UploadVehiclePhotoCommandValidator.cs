using FluentValidation;
using Rotamo.Fleet.Application.Constants;

namespace Rotamo.Fleet.Application.Commands.UploadVehiclePhoto;

/// <summary>The input rules of <see cref="UploadVehiclePhotoCommand"/>. What the bytes are is checked by Files.</summary>
public sealed class UploadVehiclePhotoCommandValidator : AbstractValidator<UploadVehiclePhotoCommand>
{
    /// <summary>Declares the rules.</summary>
    public UploadVehiclePhotoCommandValidator()
    {
        RuleFor(command => command.VehicleId).NotEmpty();
        RuleFor(command => command.Content).NotNull();
        RuleFor(command => command.FileName).NotEmpty().MaximumLength(255);
        RuleFor(command => command.Length)
            .GreaterThan(0).WithMessage("The photo is empty")
            .LessThanOrEqualTo(UploadLimits.VehiclePhotoBytes).WithMessage($"The photo must be at most {UploadLimits.VehiclePhotoBytes} bytes");
    }
}
