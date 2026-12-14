using Mediator;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Fleet.Application.Dtos;
using Rotamo.Fleet.Application.Mappings;
using Rotamo.Fleet.Application.Services.Abstractions;
using Rotamo.Fleet.Domain.Abstractions;
using Rotamo.Fleet.Domain.Entities;

namespace Rotamo.Fleet.Application.Commands.RemoveVehiclePhoto;

/// <summary>
/// Handles <see cref="RemoveVehiclePhotoCommand"/>. The vehicle stops pointing at the photo first, so a failure to
/// delete the file in Files never leaves a vehicle that points at a file that is gone.
/// </summary>
/// <param name="vehicleRepository">The vehicle repository.</param>
/// <param name="vehicleFileService">Deletes the file.</param>
public sealed class RemoveVehiclePhotoCommandHandler(
    IVehicleRepository vehicleRepository,
    IVehicleFileService vehicleFileService)
    : IRequestHandler<RemoveVehiclePhotoCommand, VehicleDto>
{
    /// <inheritdoc />
    public async ValueTask<VehicleDto> Handle(
        RemoveVehiclePhotoCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var vehicle = await vehicleRepository.FindForUpdateAsync(request.VehicleId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Vehicle), request.VehicleId);

        var previousFileId = vehicle.RemovePhoto();
        await vehicleRepository.SaveChangesAsync(cancellationToken);
        await vehicleFileService.TryDeleteAsync(previousFileId, cancellationToken);

        return vehicle.ToDto();
    }
}
