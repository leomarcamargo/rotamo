using System.Net.Http.Headers;
using Rotamo.Backoffice.ApiClients.Abstractions;
using Rotamo.Backoffice.ApiClients.Models;
using Rotamo.Backoffice.Authentication.Abstractions;

namespace Rotamo.Backoffice.ApiClients;

/// <summary>The <see cref="IFleetApiClient"/> over HTTP.</summary>
/// <param name="httpClient">The client pointed at the Fleet API.</param>
/// <param name="currentUserSession">The session of the circuit that uses the client.</param>
public sealed class FleetApiClient(
    HttpClient httpClient,
    ICurrentUserSession currentUserSession) : BackofficeApiClient(httpClient, currentUserSession), IFleetApiClient
{
    private const string VehiclesUri = "api/v1/vehicles";

    /// <inheritdoc />
    public Task<PagedResponse<VehicleResponse>> ListVehiclesAsync(
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = $"?page={page}&pageSize={pageSize}";
        if (!string.IsNullOrEmpty(status))
            query += $"&status={Uri.EscapeDataString(status)}";

        return SendAsync<PagedResponse<VehicleResponse>>(HttpMethod.Get, VehiclesUri + query, cancellationToken);
    }

    /// <inheritdoc />
    public Task<VehicleResponse> GetVehicleAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        SendAsync<VehicleResponse>(HttpMethod.Get, $"{VehiclesUri}/{id}", cancellationToken);

    /// <inheritdoc />
    public Task<VehicleResponse> CreateVehicleAsync(
        VehicleRequest request,
        CancellationToken cancellationToken) =>
        SendJsonAsync<VehicleResponse>(HttpMethod.Post, VehiclesUri, request, cancellationToken);

    /// <inheritdoc />
    public Task<VehicleResponse> UpdateVehicleAsync(
        Guid id,
        VehicleRequest request,
        CancellationToken cancellationToken) =>
        SendJsonAsync<VehicleResponse>(HttpMethod.Put, $"{VehiclesUri}/{id}", request, cancellationToken);

    /// <inheritdoc />
    public Task<VehicleResponse> PutInMaintenanceAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        SendAsync<VehicleResponse>(HttpMethod.Post, $"{VehiclesUri}/{id}/maintenance", cancellationToken);

    /// <inheritdoc />
    public Task<VehicleResponse> ActivateVehicleAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        SendAsync<VehicleResponse>(HttpMethod.Delete, $"{VehiclesUri}/{id}/maintenance", cancellationToken);

    /// <inheritdoc />
    public async Task<VehicleResponse> UploadPhotoAsync(
        Guid id,
        string fileName,
        Stream content,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);

        using var file = new StreamContent(content);

        // Files detects the real type from the bytes, so the declared one is only a placeholder.
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        using var form = new MultipartFormDataContent { { file, "photo", fileName } };

        return await SendAsync<VehicleResponse>(HttpMethod.Put, $"{VehiclesUri}/{id}/photo", form, cancellationToken);
    }

    /// <inheritdoc />
    public Task<VehicleResponse> RemovePhotoAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        SendAsync<VehicleResponse>(HttpMethod.Delete, $"{VehiclesUri}/{id}/photo", cancellationToken);
}
