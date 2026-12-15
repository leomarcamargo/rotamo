using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;

namespace Rotamo.Rides.IntegrationTests.Fakes;

/// <summary>Stands in for the Fleet service at the HTTP level, so the real client of Rides is exercised.</summary>
public sealed class FakeFleetHandler : HttpMessageHandler
{
    private readonly ConcurrentDictionary<Guid, string> _statuses = new();
    private readonly ConcurrentDictionary<Guid, Guid> _holders = new();
    private readonly ConcurrentQueue<(Guid VehicleId, Guid RideId)> _releases = new();
    private readonly Lock _reservationGate = new();
    private int _reservationsCreated;

    /// <summary>Gets or sets what runs when Fleet receives a request, to make something happen mid-flight.</summary>
    public Action? OnRequest { get; set; }

    /// <summary>Gets or sets what runs, with the vehicle, when Fleet receives a reservation, before it answers.</summary>
    public Action<Guid>? OnReservation { get; set; }

    /// <summary>Gets or sets a value indicating whether releases fail with a server error.</summary>
    public bool FailReleases { get; set; }

    /// <summary>Gets how many reservations Fleet created; a repeated key does not create another.</summary>
    public int ReservationsCreated => Volatile.Read(ref _reservationsCreated);

    /// <summary>Gets the <c>Authorization</c> header of the last request, or <see langword="null"/> when it had none.</summary>
    public string? LastAuthorization { get; private set; }

    /// <summary>Gets the releases received, in order.</summary>
    public IReadOnlyCollection<(Guid VehicleId, Guid RideId)> Releases => _releases;

    public Guid AddVehicle(string status = "Available")
    {
        var id = Guid.CreateVersion7();
        _statuses[id] = status;
        return id;
    }

    public void RemoveVehicle(Guid id) => _statuses.TryRemove(id, out _);

    /// <summary>Gets the status Fleet holds for a vehicle.</summary>
    /// <param name="id">The vehicle identifier.</param>
    /// <returns>The status.</returns>
    public string StatusOf(Guid id) => _statuses[id];

    /// <summary>Frees a vehicle, as Fleet does when it consumes the event that ended the ride.</summary>
    /// <param name="vehicleId">The vehicle identifier.</param>
    public void Free(Guid vehicleId)
    {
        _holders.TryRemove(vehicleId, out _);
        _statuses[vehicleId] = "Available";
    }

    /// <summary>Makes another ride hold a vehicle, as a reservation that won the race would.</summary>
    /// <param name="vehicleId">The vehicle identifier.</param>
    /// <param name="rideId">The ride that holds the vehicle.</param>
    public void Hold(
        Guid vehicleId,
        Guid rideId)
    {
        _statuses[vehicleId] = "Reserved";
        _holders[vehicleId] = rideId;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        LastAuthorization = request.Headers.Authorization?.ToString();
        OnRequest?.Invoke();

        // The routes Rides calls, all under /api/v1/vehicles/{id}: telemetry/latest, reservations,
        // reservations/{rideId}/confirmation and reservations/{rideId}.
        var segments = request.RequestUri!.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var vehicleId = Guid.Parse(segments[3]);
        if (!_statuses.ContainsKey(vehicleId))
            return Respond(HttpStatusCode.NotFound);

        var leaf = segments[4];
        return leaf switch
        {
            "telemetry" => Respond(HttpStatusCode.OK, new { odometerKm = 1000m, energyPercent = 80 }),
            _ => HandleReservation(request, vehicleId, segments),
        };
    }

    private static Task<HttpResponseMessage> Respond(
        HttpStatusCode statusCode,
        object? body = null) =>
        Task.FromResult(new HttpResponseMessage(statusCode)
        {
            Content = body is null ? null : JsonContent.Create(body),
        });

    private Task<HttpResponseMessage> HandleReservation(
        HttpRequestMessage request,
        Guid vehicleId,
        string[] segments)
    {
        if (request.Method == HttpMethod.Post)
        {
            OnReservation?.Invoke(vehicleId);
            var rideId = Guid.Parse(request.Headers.GetValues("Idempotency-Key").Single());

            // The real reservation is one conditional update, so the check and the change are atomic here too.
            lock (_reservationGate)
            {
                if (_holders.TryGetValue(vehicleId, out var holder) && holder == rideId)
                    return Respond(HttpStatusCode.Created);

                if (_statuses[vehicleId] != "Available")
                    return Respond(HttpStatusCode.Conflict, new { detail = $"Vehicle '{vehicleId}' is not available" });

                _statuses[vehicleId] = "Reserved";
                _holders[vehicleId] = rideId;
                _reservationsCreated++;
                return Respond(HttpStatusCode.Created);
            }
        }

        var heldRideId = Guid.Parse(segments[5]);
        if (request.Method == HttpMethod.Put)
        {
            if (!_holders.TryGetValue(vehicleId, out var holder) || holder != heldRideId)
                return Respond(HttpStatusCode.NotFound);

            _statuses[vehicleId] = "InRide";
            return Respond(HttpStatusCode.NoContent);
        }

        // DELETE: releasing is idempotent, and a ride that holds nothing is a no-op.
        _releases.Enqueue((vehicleId, heldRideId));
        if (FailReleases)
            return Respond(HttpStatusCode.InternalServerError);

        if (_holders.TryGetValue(vehicleId, out var current) && current == heldRideId)
        {
            _holders.TryRemove(vehicleId, out _);
            _statuses[vehicleId] = "Available";
        }

        return Respond(HttpStatusCode.NoContent);
    }
}
