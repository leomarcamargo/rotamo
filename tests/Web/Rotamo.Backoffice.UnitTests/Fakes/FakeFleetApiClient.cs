using Rotamo.Backoffice.ApiClients.Abstractions;
using Rotamo.Backoffice.ApiClients.Models;

namespace Rotamo.Backoffice.UnitTests.Fakes;

/// <summary>A Fleet client that only knows how many vehicles each status has. Anything else is not used by the tests.</summary>
public sealed class FakeFleetApiClient : IFleetApiClient
{
    /// <summary>Gets how many vehicles each status has. A status that is not here has none.</summary>
    public Dictionary<string, int> CountsByStatus { get; } = [];

    public Task<PagedResponse<VehicleResponse>> ListVehiclesAsync(
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken) =>
        Task.FromResult(new PagedResponse<VehicleResponse>([], page, pageSize, CountsByStatus.GetValueOrDefault(status ?? string.Empty)));

    public Task<VehicleResponse> GetVehicleAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<VehicleResponse> CreateVehicleAsync(
        VehicleRequest request,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<VehicleResponse> UpdateVehicleAsync(
        Guid id,
        VehicleRequest request,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<VehicleResponse> PutInMaintenanceAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<VehicleResponse> ActivateVehicleAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<VehicleResponse> UploadPhotoAsync(
        Guid id,
        string fileName,
        Stream content,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<VehicleResponse> RemovePhotoAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}
