using Rotamo.Rides.Application.Clients.Fleet;
using Rotamo.Rides.Application.Clients.Fleet.Models;

namespace Rotamo.Rides.UnitTests.Fakes;

/// <summary>A Fleet client that records the releases and can fail them. Its other calls are not used.</summary>
public sealed class FakeFleetClient : IFleetClient
{
    /// <summary>Gets the releases received, in order.</summary>
    public List<(Guid VehicleId, Guid RideId)> Releases { get; } = [];

    /// <summary>Gets or sets how many releases fail before one succeeds, as when Fleet is briefly unreachable.</summary>
    public int FailedReleases { get; set; }

    /// <summary>Gets or sets whether every release fails, as when Fleet is unreachable.</summary>
    public bool ThrowOnRelease { get; set; }

    /// <summary>Gets how many vehicles were reserved.</summary>
    public int Reservations { get; private set; }

    /// <summary>Gets how many reservations were confirmed.</summary>
    public int Confirmations { get; private set; }

    /// <summary>Gets the token of the last release.</summary>
    public CancellationToken LastReleaseToken { get; private set; }

    public Task ReleaseReservationAsync(
        Guid vehicleId,
        Guid rideId,
        CancellationToken cancellationToken)
    {
        Releases.Add((vehicleId, rideId));
        LastReleaseToken = cancellationToken;

        if (FailedReleases > 0)
        {
            FailedReleases--;
            return Task.FromException(new HttpRequestException("Fleet is unreachable."));
        }

        return ThrowOnRelease
            ? Task.FromException(new HttpRequestException("Fleet is unreachable."))
            : Task.CompletedTask;
    }

    public Task<VehicleTelemetry> GetLatestTelemetryAsync(
        Guid vehicleId,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task ReserveVehicleAsync(
        Guid vehicleId,
        Guid rideId,
        CancellationToken cancellationToken)
    {
        Reservations++;
        return Task.CompletedTask;
    }

    public Task ConfirmReservationAsync(
        Guid vehicleId,
        Guid rideId,
        CancellationToken cancellationToken)
    {
        Confirmations++;
        return Task.CompletedTask;
    }
}
