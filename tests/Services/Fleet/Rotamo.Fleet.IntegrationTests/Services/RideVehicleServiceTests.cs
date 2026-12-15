using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Fleet.Application.Services.Abstractions;
using Rotamo.Fleet.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Fleet.IntegrationTests.Services;

public sealed class RideVehicleServiceTests(FleetApiFactory fleetApiFactory) : IClassFixture<FleetApiFactory>
{
    private readonly HttpClient _ridesClient = fleetApiFactory.CreateRidesClient();
    private readonly HttpClient _operatorClient = fleetApiFactory.CreateOperatorClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task UnlockAsync_WhenTheVehicleIsReserved_ShouldPutItInTheRideAndSaveVehicleUnlocked()
    {
        var (vehicleId, rideId) = await ReservedVehicleAsync();

        await UnlockAsync(Guid.CreateVersion7(), 1, rideId, vehicleId);

        (await StatusAsync(vehicleId)).ShouldBe("InRide");
        (await fleetApiFactory.OutboxTypesAsync(vehicleId)).ShouldBe(["vehicle.unlocked.v1"]);
    }

    [Fact]
    public async Task UnlockAsync_WhenTheTelematicsRefuses_ShouldKeepTheReservationAndSaveVehicleUnlockFailed()
    {
        var (vehicleId, rideId) = await ReservedVehicleAsync(FleetApiFactory.UnlockFailurePlate);

        await UnlockAsync(Guid.CreateVersion7(), 1, rideId, vehicleId);

        // Rides fails the ride and answers with RideFailed, which releases the vehicle.
        (await StatusAsync(vehicleId)).ShouldBe("Reserved");
        (await fleetApiFactory.OutboxTypesAsync(vehicleId)).ShouldBe(["vehicle.unlock-failed.v1"]);
    }

    [Fact]
    public async Task UnlockAsync_WhenTheRideHasNoReservation_ShouldSaveVehicleUnlockFailed()
    {
        var vehicleId = await NewVehicleAsync();

        await UnlockAsync(Guid.CreateVersion7(), 1, Guid.CreateVersion7(), vehicleId);

        (await StatusAsync(vehicleId)).ShouldBe("Available");
        (await fleetApiFactory.OutboxTypesAsync(vehicleId)).ShouldBe(["vehicle.unlock-failed.v1"]);
    }

    [Fact]
    public async Task UnlockAsync_WhenTheMessageIsRepeated_ShouldSaveOneEvent()
    {
        var (vehicleId, rideId) = await ReservedVehicleAsync();
        var messageId = Guid.CreateVersion7();

        await UnlockAsync(messageId, 1, rideId, vehicleId);
        await UnlockAsync(messageId, 1, rideId, vehicleId);

        (await fleetApiFactory.OutboxTypesAsync(vehicleId)).ShouldBe(["vehicle.unlocked.v1"]);
    }

    [Fact]
    public async Task UnlockAsync_WhenTheRideWasAlreadyReleasedByANewerEvent_ShouldIgnoreTheMessage()
    {
        var (vehicleId, rideId) = await ReservedVehicleAsync();

        // RideFailed (version 2) arrives before RideRequested (version 1).
        await ReleaseAsync(Guid.CreateVersion7(), 2, rideId, vehicleId);
        await UnlockAsync(Guid.CreateVersion7(), 1, rideId, vehicleId);

        (await StatusAsync(vehicleId)).ShouldBe("Available");
        (await fleetApiFactory.OutboxTypesAsync(vehicleId)).ShouldBeEmpty();
    }

    [Fact]
    public async Task ReleaseAsync_WhenTheRideFinished_ShouldLockAndFreeTheVehicle()
    {
        var (vehicleId, rideId) = await ReservedVehicleAsync();
        await UnlockAsync(Guid.CreateVersion7(), 1, rideId, vehicleId);

        await ReleaseAsync(Guid.CreateVersion7(), 3, rideId, vehicleId);

        (await StatusAsync(vehicleId)).ShouldBe("Available");
    }

    [Fact]
    public async Task ReleaseAsync_WhenTheRideFailedBeforeTheUnlock_ShouldFreeTheReservedVehicle()
    {
        var (vehicleId, rideId) = await ReservedVehicleAsync();

        await ReleaseAsync(Guid.CreateVersion7(), 2, rideId, vehicleId);

        (await StatusAsync(vehicleId)).ShouldBe("Available");
    }

    [Fact]
    public async Task ReleaseAsync_WhenAnOlderVersionArrivesLater_ShouldIgnoreIt()
    {
        var (vehicleId, rideId) = await ReservedVehicleAsync();
        await ReleaseAsync(Guid.CreateVersion7(), 3, rideId, vehicleId);

        // The vehicle goes to another ride, and a late event of the first ride must not free it.
        var nextRideId = Guid.CreateVersion7();
        (await ReserveAsync(vehicleId, nextRideId)).EnsureSuccessStatusCode();
        await ReleaseAsync(Guid.CreateVersion7(), 2, rideId, vehicleId);

        (await StatusAsync(vehicleId)).ShouldBe("Reserved");
    }

    private async Task UnlockAsync(
        Guid messageId,
        long rideVersion,
        Guid rideId,
        Guid vehicleId)
    {
        await using var scope = fleetApiFactory.Services.CreateAsyncScope();
        var rideVehicleService = scope.ServiceProvider.GetRequiredService<IRideVehicleService>();
        await rideVehicleService.UnlockAsync(messageId, rideVersion, rideId, vehicleId, Cancellation);
    }

    private async Task ReleaseAsync(
        Guid messageId,
        long rideVersion,
        Guid rideId,
        Guid vehicleId)
    {
        await using var scope = fleetApiFactory.Services.CreateAsyncScope();
        var rideVehicleService = scope.ServiceProvider.GetRequiredService<IRideVehicleService>();
        await rideVehicleService.ReleaseAsync(messageId, rideVersion, rideId, vehicleId, Cancellation);
    }

    private async Task<(Guid VehicleId, Guid RideId)> ReservedVehicleAsync(string? plate = null)
    {
        var vehicleId = await NewVehicleAsync(plate);
        var rideId = Guid.CreateVersion7();
        (await ReserveAsync(vehicleId, rideId)).EnsureSuccessStatusCode();

        return (vehicleId, rideId);
    }

    private async Task<Guid> NewVehicleAsync(string? plate = null)
    {
        var response = await _operatorClient.PostAsJsonAsync(
            "/api/v1/vehicles",
            new { plate = plate ?? Guid.NewGuid().ToString("N")[..10], model = "Compact", category = "Economy", energyType = "Electric" },
            Cancellation);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation)).GetProperty("id").GetGuid();
    }

    private async Task<HttpResponseMessage> ReserveAsync(
        Guid vehicleId,
        Guid rideId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/vehicles/{vehicleId}/reservations");
        request.Headers.Add("Idempotency-Key", rideId.ToString());

        return await _ridesClient.SendAsync(request, Cancellation);
    }

    private async Task<string?> StatusAsync(Guid vehicleId)
    {
        var status = await _operatorClient.GetFromJsonAsync<JsonElement>($"/api/v1/vehicles/{vehicleId}/status", Cancellation);

        return status.GetProperty("status").GetString();
    }
}
