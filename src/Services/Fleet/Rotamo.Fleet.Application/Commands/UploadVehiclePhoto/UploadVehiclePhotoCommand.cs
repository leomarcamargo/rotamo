using Mediator;
using Rotamo.Fleet.Application.Dtos;

namespace Rotamo.Fleet.Application.Commands.UploadVehiclePhoto;

/// <summary>Replaces the photo of a vehicle.</summary>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="Content">The photo content, positioned at its start.</param>
/// <param name="Length">The size of the content in bytes.</param>
/// <param name="FileName">The name the operator gave the file.</param>
public sealed record UploadVehiclePhotoCommand(
    Guid VehicleId,
    Stream Content,
    long Length,
    string FileName) : IRequest<VehicleDto>;
