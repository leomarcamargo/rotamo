using Rotamo.Backoffice.ApiClients.Exceptions;
using Rotamo.Backoffice.ApiClients.Models;

namespace Rotamo.Backoffice.ApiClients.Abstractions;

/// <summary>The calls the back office makes to the Fleet API, with the token of the signed-in operator.</summary>
public interface IFleetApiClient
{
    /// <summary>Lists one page of vehicles ordered by plate.</summary>
    /// <param name="status">Only this status, when given.</param>
    /// <param name="page">The page number, starting at 1.</param>
    /// <param name="pageSize">How many vehicles a page holds.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ApiException">The API refused the request.</exception>
    Task<PagedResponse<VehicleResponse>> ListVehiclesAsync(
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    /// <summary>Reads a vehicle.</summary>
    /// <param name="id">The vehicle.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The vehicle.</returns>
    /// <exception cref="ApiException">The API refused the request.</exception>
    Task<VehicleResponse> GetVehicleAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <summary>Registers a vehicle.</summary>
    /// <param name="request">The registration data.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The new vehicle.</returns>
    /// <exception cref="ApiException">The API refused the request.</exception>
    Task<VehicleResponse> CreateVehicleAsync(
        VehicleRequest request,
        CancellationToken cancellationToken);

    /// <summary>Changes the registration data of a vehicle.</summary>
    /// <param name="id">The vehicle.</param>
    /// <param name="request">The registration data.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The changed vehicle.</returns>
    /// <exception cref="ApiException">The API refused the request.</exception>
    Task<VehicleResponse> UpdateVehicleAsync(
        Guid id,
        VehicleRequest request,
        CancellationToken cancellationToken);

    /// <summary>Takes a vehicle out for maintenance.</summary>
    /// <param name="id">The vehicle.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The vehicle.</returns>
    /// <exception cref="ApiException">The API refused the request.</exception>
    Task<VehicleResponse> PutInMaintenanceAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <summary>Offers a vehicle again after maintenance.</summary>
    /// <param name="id">The vehicle.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The vehicle.</returns>
    /// <exception cref="ApiException">The API refused the request.</exception>
    Task<VehicleResponse> ActivateVehicleAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <summary>Replaces the photo of a vehicle.</summary>
    /// <param name="id">The vehicle.</param>
    /// <param name="fileName">The name of the file.</param>
    /// <param name="content">The photo, positioned at its start.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The vehicle with its new photo.</returns>
    /// <exception cref="ApiException">The API refused the request.</exception>
    Task<VehicleResponse> UploadPhotoAsync(
        Guid id,
        string fileName,
        Stream content,
        CancellationToken cancellationToken);

    /// <summary>Removes the photo of a vehicle.</summary>
    /// <param name="id">The vehicle.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The vehicle.</returns>
    /// <exception cref="ApiException">The API refused the request.</exception>
    Task<VehicleResponse> RemovePhotoAsync(
        Guid id,
        CancellationToken cancellationToken);
}
