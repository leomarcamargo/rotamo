using Mediator;
using Rotamo.Application.Core.Pagination;
using Rotamo.Fleet.Application.Dtos;
using Rotamo.Fleet.Application.Mappings;
using Rotamo.Fleet.Application.Services.Abstractions;
using Rotamo.Fleet.Domain.Abstractions;
using Rotamo.Fleet.Domain.Entities;

namespace Rotamo.Fleet.Application.Queries.ListVehicles;

/// <summary>Handles <see cref="ListVehiclesQuery"/>.</summary>
/// <param name="vehicleRepository">The vehicle repository.</param>
/// <param name="vehicleFileService">Signs the URLs of the photos in one call.</param>
public sealed class ListVehiclesQueryHandler(
    IVehicleRepository vehicleRepository,
    IVehicleFileService vehicleFileService)
    : IRequestHandler<ListVehiclesQuery, PagedResult<VehicleDto>>
{
    /// <inheritdoc />
    public async ValueTask<PagedResult<VehicleDto>> Handle(
        ListVehiclesQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var (items, totalCount) = await vehicleRepository.ListAsync(
            request.Status,
            request.Category,
            request.EnergyType,
            (request.Page - 1) * request.PageSize,
            request.PageSize,
            cancellationToken);

        var photoUrls = await vehicleFileService.GetUrlsAsync(
            items.Select(vehicle => vehicle.PhotoFileId),
            cancellationToken);

        return new PagedResult<VehicleDto>(
            [.. items.Select(vehicle => vehicle.ToDto(ResolvePhotoUrl(vehicle, photoUrls)))],
            request.Page,
            request.PageSize,
            totalCount);
    }

    private static Uri? ResolvePhotoUrl(
        Vehicle vehicle,
        IReadOnlyDictionary<Guid, Uri> photoUrls) =>
        vehicle.PhotoFileId is { } fileId ? photoUrls.GetValueOrDefault(fileId) : null;
}
