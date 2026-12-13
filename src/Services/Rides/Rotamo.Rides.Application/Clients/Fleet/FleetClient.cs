using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;
using Rotamo.Rides.Application.Clients.Fleet.Models;

namespace Rotamo.Rides.Application.Clients.Fleet;

/// <summary>
/// The HTTP implementation of <see cref="IFleetClient"/>. Handlers depend on the interface, never on this class.
/// </summary>
/// <param name="httpClient">The client pointed at the Fleet service.</param>
public sealed class FleetClient(HttpClient httpClient) : IFleetClient
{
    private static readonly JsonSerializerOptions _jsonSerializerOptions = new(JsonSerializerDefaults.Web);

    /// <inheritdoc />
    public async Task<VehicleTelemetry> GetLatestTelemetryAsync(
        Guid vehicleId,
        CancellationToken cancellationToken)
    {
        var uri = new Uri($"/api/v1/vehicles/{vehicleId}/telemetry/latest", UriKind.Relative);
        using var request = new HttpRequestMessage(HttpMethod.Get, uri)
            .WithTokenScope(Audiences.FleetApi, Scopes.FleetTelemetryRead);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new EntityNotFoundException("Vehicle", vehicleId);

        EnsureSuccess(response);
        var body = await response.Content
            .ReadFromJsonAsync<VehicleTelemetry>(_jsonSerializerOptions, cancellationToken);

        return body ?? throw new InvalidOperationException("Fleet returned an empty telemetry reading.");
    }

    /// <inheritdoc />
    public async Task ReserveVehicleAsync(
        Guid vehicleId,
        Guid rideId,
        CancellationToken cancellationToken)
    {
        // The ride id is the idempotency key. The call is never retried automatically: a repeat is safe, but the
        // caller decides when to repeat.
        using var request = new HttpRequestMessage(HttpMethod.Post, ReservationsUri(vehicleId))
            .WithTokenScope(Audiences.FleetApi, Scopes.FleetReservationsWrite);

        request.Headers.Add("Idempotency-Key", rideId.ToString());

        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new EntityNotFoundException("Vehicle", vehicleId);

        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            var message = await ConflictMessageAsync(
                response,
                $"Vehicle '{vehicleId}' could not be reserved",
                cancellationToken);

            throw new BusinessException(message);
        }

        EnsureSuccess(response);
    }

    /// <inheritdoc />
    public async Task ConfirmReservationAsync(
        Guid vehicleId,
        Guid rideId,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, ReservationUri(vehicleId, rideId, "/confirmation"))
            .WithTokenScope(Audiences.FleetApi, Scopes.FleetReservationsWrite);

        using var response = await httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new EntityNotFoundException("Reservation", rideId);

        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            var message = await ConflictMessageAsync(
                response,
                $"The reservation of vehicle '{vehicleId}' could not be confirmed",
                cancellationToken);

            throw new BusinessException(message);
        }

        EnsureSuccess(response);
    }

    /// <inheritdoc />
    public async Task ReleaseReservationAsync(
        Guid vehicleId,
        Guid rideId,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, ReservationUri(vehicleId, rideId, string.Empty))
            .WithTokenScope(Audiences.FleetApi, Scopes.FleetReservationsWrite);

        using var response = await httpClient.SendAsync(request, cancellationToken);

        // Releasing is idempotent: a vehicle that is gone holds nothing.
        if (response.StatusCode == HttpStatusCode.NotFound)
            return;

        EnsureSuccess(response);
    }

    // A refused token is a configuration problem, not a failure of Fleet: the message names it so the log is not just
    // "403 (Forbidden)".
    private static void EnsureSuccess(HttpResponseMessage response)
    {
        var refused = response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden;
        if (refused)
        {
            throw new HttpRequestException(
                $"Fleet refused the token of Rides ({(int)response.StatusCode}). Check the audience, the scopes and the client of 'rotamo-rides' in Keycloak.",
                inner: null,
                response.StatusCode);
        }

        response.EnsureSuccessStatusCode();
    }

    // Fleet explains a conflict in the detail of its ProblemDetails; without a readable body the fallback stands alone.
    private static async Task<string> ConflictMessageAsync(
        HttpResponseMessage response,
        string fallback,
        CancellationToken cancellationToken)
    {
        try
        {
            var problem = await response.Content
                .ReadFromJsonAsync<FleetProblemResponse>(_jsonSerializerOptions, cancellationToken);

            return string.IsNullOrWhiteSpace(problem?.Detail) ? fallback : $"{fallback}: {problem.Detail}";
        }
        catch (JsonException)
        {
            return fallback;
        }
    }

    private static Uri ReservationsUri(Guid vehicleId) =>
        new($"/api/v1/vehicles/{vehicleId}/reservations", UriKind.Relative);

    private static Uri ReservationUri(
        Guid vehicleId,
        Guid rideId,
        string suffix) =>
        new($"/api/v1/vehicles/{vehicleId}/reservations/{rideId}{suffix}", UriKind.Relative);
}
