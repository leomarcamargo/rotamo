using Mediator;
using Rotamo.Fleet.Application.Dtos;

namespace Rotamo.Fleet.Application.Commands.RemoveVehiclePhoto;

/// <summary>Removes the photo of a vehicle.</summary>
/// <param name="VehicleId">The vehicle.</param>
public sealed record RemoveVehiclePhotoCommand(Guid VehicleId) : IRequest<VehicleDto>;
