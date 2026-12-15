using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Rides.Domain.Entities;
using Rotamo.Rides.Infrastructure.Data.Contexts;
using Rotamo.Rides.IntegrationTests.Extensions;
using Rotamo.Rides.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Rides.IntegrationTests.Endpoints;

[Collection(RidesApiDefinition.Name)]
public sealed class RideLifecycleTests(RidesApiFactory ridesApiFactory)
{
    private readonly HttpClient _httpClient = ridesApiFactory.CreateClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task StartRide_WhenTheVehicleIsAvailable_ShouldReserveTheVehicleAndSaveRideRequested()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();

        var response = await StartAsync(vehicleId, Guid.NewGuid());

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var rideId = (await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation)).GetProperty("id").GetGuid();

        // Fleet confirms the reservation when it unlocks the vehicle, so it is only reserved here.
        ridesApiFactory.FleetHandler.StatusOf(vehicleId).ShouldBe("Reserved");
        (await ridesApiFactory.OutboxTypesAsync(rideId)).ShouldBe(["ride.requested.v1"]);
    }

    [Fact]
    public async Task VehicleUnlocked_WhenTheRideIsPending_ShouldStartTheRideAndSaveRideStarted()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var accountId = Guid.NewGuid();
        var rideId = await StartAndReadIdAsync(vehicleId, accountId);

        await ridesApiFactory.UnlockAsync(rideId);

        (await GetRideAsync(rideId, accountId)).GetProperty("status").GetString().ShouldBe("InProgress");
        (await ridesApiFactory.OutboxTypesAsync(rideId)).ShouldBe(["ride.requested.v1", "ride.started.v1"]);
    }

    [Fact]
    public async Task StartRide_WhenStoringTheRideFails_ShouldReleaseTheReservation()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var releasesBefore = ridesApiFactory.FleetHandler.Releases.Count;

        // Another start slips in after the checks and before the write, so the unique index refuses this ride.
        ridesApiFactory.FleetHandler.OnReservation = _ => StoreActiveRideOf(vehicleId);
        HttpResponseMessage response;
        try
        {
            response = await StartAsync(vehicleId, Guid.NewGuid());
        }
        finally
        {
            ridesApiFactory.FleetHandler.OnReservation = null;
        }

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var release = ridesApiFactory.FleetHandler.Releases.Skip(releasesBefore).ShouldHaveSingleItem();
        release.VehicleId.ShouldBe(vehicleId);
        ridesApiFactory.FleetHandler.StatusOf(vehicleId).ShouldBe("Available");
    }

    [Fact]
    public async Task StartRide_WhenTheVehicleIsAlreadyHeldInFleet_ShouldReturnConflictAndCreateNoRide()
    {
        // Another ride takes the vehicle in Fleet just before this reservation, which Fleet then refuses.
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var accountId = Guid.NewGuid();
        ridesApiFactory.FleetHandler.OnReservation = _ => ridesApiFactory.FleetHandler.Hold(vehicleId, Guid.NewGuid());
        try
        {
            var response = await StartAsync(vehicleId, accountId);

            response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        }
        finally
        {
            ridesApiFactory.FleetHandler.OnReservation = null;
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/rides/vehicle/{vehicleId}");
        request.WithAccount(accountId);
        var ofVehicle = await (await _httpClient.SendAsync(request, Cancellation)).Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        ofVehicle.GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task FinishRide_WhenTheRideIsInProgress_ShouldSaveRideFinishedAndLeaveTheReleaseToFleet()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var accountId = Guid.NewGuid();
        var rideId = await StartAndReadIdAsync(vehicleId, accountId);
        await ridesApiFactory.UnlockAsync(rideId);
        var releasesBefore = ridesApiFactory.FleetHandler.Releases.Count;

        (await PatchAsync($"/api/v1/rides/{rideId}/finish", accountId)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Fleet releases the vehicle when it consumes the event, not Rides.
        ridesApiFactory.FleetHandler.Releases.Count.ShouldBe(releasesBefore);
        (await ridesApiFactory.OutboxTypesAsync(rideId)).ShouldBe(["ride.requested.v1", "ride.started.v1", "ride.finished.v1"]);
    }

    [Fact]
    public async Task FinishRide_WhenTheVehicleWasNotUnlockedYet_ShouldReturnConflict()
    {
        var accountId = Guid.NewGuid();
        var rideId = await StartAndReadIdAsync(ridesApiFactory.FleetHandler.AddVehicle(), accountId);

        var response = await PatchAsync($"/api/v1/rides/{rideId}/finish", accountId);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task CancelRide_WhenTheRideIsPending_ShouldSaveRideCancelledAndLeaveTheReleaseToFleet()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var accountId = Guid.NewGuid();
        var rideId = await StartAndReadIdAsync(vehicleId, accountId);
        var releasesBefore = ridesApiFactory.FleetHandler.Releases.Count;

        (await PatchAsync($"/api/v1/rides/{rideId}/cancel", accountId)).StatusCode.ShouldBe(HttpStatusCode.OK);

        ridesApiFactory.FleetHandler.Releases.Count.ShouldBe(releasesBefore);
        (await ridesApiFactory.OutboxTypesAsync(rideId)).ShouldBe(["ride.requested.v1", "ride.cancelled.v1"]);
    }

    [Fact]
    public async Task GetMyRides_WhenFilteredAndPaged_ShouldReturnOnlyTheRidesOfTheAccount()
    {
        var accountId = Guid.NewGuid();
        var finishedId = await StartAndReadIdAsync(ridesApiFactory.FleetHandler.AddVehicle(), accountId);
        await ridesApiFactory.UnlockAsync(finishedId);
        (await PatchAsync($"/api/v1/rides/{finishedId}/finish", accountId)).EnsureSuccessStatusCode();
        var activeId = await StartAndReadIdAsync(ridesApiFactory.FleetHandler.AddVehicle(), accountId);
        await StartAndReadIdAsync(ridesApiFactory.FleetHandler.AddVehicle());

        var all = await GetMineAsync(accountId, "?pageSize=1&page=1");
        var finished = await GetMineAsync(accountId, "?status=Finished");

        all.GetProperty("totalCount").GetInt32().ShouldBe(2);
        all.GetProperty("items").EnumerateArray().Select(ride => ride.GetProperty("id").GetGuid()).ShouldBe([activeId]);
        finished.GetProperty("items").EnumerateArray().Select(ride => ride.GetProperty("id").GetGuid()).ShouldBe([finishedId]);
    }

    [Fact]
    public async Task GetMyRides_WhenThereIsNoToken_ShouldReturnUnauthorized()
    {
        var response = await _httpClient.GetAsync("/api/v1/rides", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("?page=0")]
    [InlineData("?pageSize=101")]
    [InlineData("?status=Unknown")]
    public async Task GetMyRides_WhenTheQueryIsInvalid_ShouldReturnBadRequest(string query)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/rides{query}");
        request.WithAccount(Guid.NewGuid());

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    // Stores a ride that is already active for the vehicle, as a concurrent start that won the race would.
    private void StoreActiveRideOf(Guid vehicleId)
    {
        using var scope = ridesApiFactory.Services.CreateScope();
        var ridesDbContext = scope.ServiceProvider.GetRequiredService<RidesDbContext>();
        var ride = Ride.Request(vehicleId, Guid.NewGuid());
        ridesDbContext.Rides.Add(ride);
        ridesDbContext.SaveChanges();
    }

    private async Task<Guid> StartAndReadIdAsync(
        Guid vehicleId,
        Guid? accountId = null)
    {
        var response = await StartAsync(vehicleId, accountId ?? Guid.NewGuid());
        response.EnsureSuccessStatusCode();
        var created = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        return created.GetProperty("id").GetGuid();
    }

    private async Task<HttpResponseMessage> StartAsync(
        Guid vehicleId,
        Guid accountId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/rides")
        {
            Content = JsonContent.Create(new { vehicleId }),
        };
        request.WithAccount(accountId);

        return await _httpClient.SendAsync(request, Cancellation);
    }

    private async Task<JsonElement> GetMineAsync(
        Guid accountId,
        string query)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/rides{query}");
        request.WithAccount(accountId);
        var response = await _httpClient.SendAsync(request, Cancellation);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
    }

    private async Task<HttpResponseMessage> PatchAsync(
        string route,
        Guid accountId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Patch, route);
        request.WithAccount(accountId);

        return await _httpClient.SendAsync(request, Cancellation);
    }

    private async Task<JsonElement> GetRideAsync(
        Guid rideId,
        Guid accountId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/rides/{rideId}");
        request.WithAccount(accountId);
        var response = await _httpClient.SendAsync(request, Cancellation);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
    }
}
