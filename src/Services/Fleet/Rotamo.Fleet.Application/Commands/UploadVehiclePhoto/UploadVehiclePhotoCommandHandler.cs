using Mediator;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Fleet.Application.Clients.Files;
using Rotamo.Fleet.Application.Constants;
using Rotamo.Fleet.Application.Dtos;
using Rotamo.Fleet.Application.Mappings;
using Rotamo.Fleet.Application.Services.Abstractions;
using Rotamo.Fleet.Domain.Abstractions;
using Rotamo.Fleet.Domain.Entities;

namespace Rotamo.Fleet.Application.Commands.UploadVehiclePhoto;

/// <summary>
/// Handles <see cref="UploadVehiclePhotoCommand"/>. The photo goes to Files, which checks it and keeps it pending. It is
/// confirmed before the vehicle points at it, so the vehicle never refers to a file that is about to expire. If the
/// confirmation or the save fails, the new file is deleted. The previous photo is deleted after the save; if Files does
/// not answer, it stays behind and is logged.
/// </summary>
/// <param name="vehicleRepository">The vehicle repository.</param>
/// <param name="filesClient">The client of the Files service.</param>
/// <param name="vehicleFileService">Gets the URL of the new photo and deletes the old file.</param>
public sealed class UploadVehiclePhotoCommandHandler(
    IVehicleRepository vehicleRepository,
    IFilesClient filesClient,
    IVehicleFileService vehicleFileService)
    : IRequestHandler<UploadVehiclePhotoCommand, VehicleDto>
{
    /// <inheritdoc />
    public async ValueTask<VehicleDto> Handle(
        UploadVehiclePhotoCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var vehicle = await vehicleRepository.FindForUpdateAsync(request.VehicleId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Vehicle), request.VehicleId);

        var file = await filesClient.UploadAsync(
            FileFolders.VehicleImages,
            vehicle.Id,
            request.FileName,
            request.Content,
            cancellationToken);

        Guid? previousFileId;

        try
        {
            await filesClient.ConfirmAsync(file.Id, cancellationToken);
            previousFileId = vehicle.ReplacePhoto(file.Id);
            await vehicleRepository.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await vehicleFileService.TryDeleteAsync(file.Id, CancellationToken.None);
            throw;
        }

        await vehicleFileService.TryDeleteAsync(previousFileId, cancellationToken);

        var photoUrl = await vehicleFileService.GetUrlAsync(file.Id, cancellationToken);
        return vehicle.ToDto(photoUrl);
    }
}
