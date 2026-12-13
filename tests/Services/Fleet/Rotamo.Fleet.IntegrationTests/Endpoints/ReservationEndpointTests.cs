using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Fleet.Infrastructure.Data.Contexts;
using Rotamo.Fleet.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Fleet.IntegrationTests.Endpoints;

public sealed class ReservationEndpointTests(FleetApiFactory fleetApiFactory) : IClassFixture<FleetApiFactory>
{
    private const int ConcurrentRequests = 20;

    private readonly HttpClient _httpClient = fleetApiFactory.CreateRidesClient();
    private readonly HttpClient _operatorClient = fleetApiFactory.CreateOperatorClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ReserveVehicle_WhenTheVehicleIsAvailable_ShouldReserveItForFiveMinutes()
    {
        var vehicleId = await NewVehicleAsync();
        var rideId = Guid.CreateVersion7();
        var now = fleetApiFactory.TimeProvider.GetUtcNow();

        var response = await ReserveAsync(vehicleId, rideId);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Headers.Location!.ToString().ShouldBe($"/api/v1/vehicles/{vehicleId}/reservations/{rideId}");
        var reservation = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        reservation.GetProperty("rideId").GetGuid().ShouldBe(rideId);
        reservation.GetProperty("vehicleId").GetGuid().ShouldBe(vehicleId);
        reservation.GetProperty("expiresAt").GetDateTimeOffset().ShouldBe(now.AddMinutes(5));
        (await StatusAsync(vehicleId)).ShouldBe("Reserved");
    }

    [Fact]
    public async Task ReserveVehicle_WhenManyRidesAskAtOnce_ShouldReserveItForOnlyOne()
    {
        var vehicleId = await NewVehicleAsync();

        var responses = await Task.WhenAll(
            Enumerable.Range(0, ConcurrentRequests).Select(_ => ReserveAsync(vehicleId, Guid.CreateVersion7())));

        responses.Count(response => response.StatusCode == HttpStatusCode.Created).ShouldBe(1);
        responses.Count(response => response.StatusCode == HttpStatusCode.Conflict).ShouldBe(ConcurrentRequests - 1);
        (await ReservationCountAsync(vehicleId)).ShouldBe(1);
    }

    [Fact]
    public async Task ReserveVehicle_WhenTheSameKeyArrivesAtOnce_ShouldReturnTheSameReservationToAll()
    {
        var vehicleId = await NewVehicleAsync();
        var rideId = Guid.CreateVersion7();

        var responses = await Task.WhenAll(
            Enumerable.Range(0, ConcurrentRequests).Select(_ => ReserveAsync(vehicleId, rideId)));

        responses.ShouldAllBe(response => response.StatusCode == HttpStatusCode.Created);
        var bodies = await Task.WhenAll(responses.Select(response => response.Content.ReadAsStringAsync(Cancellation)));
        bodies.Distinct().Count().ShouldBe(1);
        (await ReservationCountAsync(vehicleId)).ShouldBe(1);
    }

    [Fact]
    public async Task ReserveVehicle_WhenTheKeyWasUsedOnAnotherVehicle_ShouldReturnConflict()
    {
        var rideId = Guid.CreateVersion7();
        (await ReserveAsync(await NewVehicleAsync(), rideId)).EnsureSuccessStatusCode();
        var otherVehicleId = await NewVehicleAsync();

        var response = await ReserveAsync(otherVehicleId, rideId);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await StatusAsync(otherVehicleId)).ShouldBe("Available");
    }

    [Fact]
    public async Task ReserveVehicle_WhenTheReservationWasReleased_ShouldReturnConflictForTheSameKey()
    {
        var vehicleId = await NewVehicleAsync();
        var rideId = Guid.CreateVersion7();
        (await ReserveAsync(vehicleId, rideId)).EnsureSuccessStatusCode();
        (await ReleaseAsync(vehicleId, rideId)).EnsureSuccessStatusCode();

        var response = await ReserveAsync(vehicleId, rideId);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await StatusAsync(vehicleId)).ShouldBe("Available");
    }

    [Fact]
    public async Task ReserveVehicle_WhenNoKeyIsSent_ShouldReturnBadRequest()
    {
        var vehicleId = await NewVehicleAsync();

        var response = await _httpClient.PostAsync($"/api/v1/vehicles/{vehicleId}/reservations", null, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        problem.GetProperty("errors").TryGetProperty("idempotencyKey", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task ReserveVehicle_WhenTheVehicleDoesNotExist_ShouldReturnNotFound()
    {
        var response = await ReserveAsync(Guid.NewGuid(), Guid.CreateVersion7());

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ReleaseReservation_WhenRepeated_ShouldKeepTheVehicleAvailable()
    {
        var vehicleId = await NewVehicleAsync();
        var rideId = Guid.CreateVersion7();
        (await ReserveAsync(vehicleId, rideId)).EnsureSuccessStatusCode();

        var first = await ReleaseAsync(vehicleId, rideId);
        var second = await ReleaseAsync(vehicleId, rideId);

        first.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        second.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await StatusAsync(vehicleId)).ShouldBe("Available");
    }

    [Fact]
    public async Task ReleaseReservation_WhenAnotherRideHoldsTheVehicle_ShouldChangeNothing()
    {
        var vehicleId = await NewVehicleAsync();
        var oldRideId = Guid.CreateVersion7();
        (await ReserveAsync(vehicleId, oldRideId)).EnsureSuccessStatusCode();
        (await ReleaseAsync(vehicleId, oldRideId)).EnsureSuccessStatusCode();
        (await ReserveAsync(vehicleId, Guid.CreateVersion7())).EnsureSuccessStatusCode();

        var response = await ReleaseAsync(vehicleId, oldRideId);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await StatusAsync(vehicleId)).ShouldBe("Reserved");
    }

    [Fact]
    public async Task ConfirmReservation_WhenRepeated_ShouldKeepTheVehicleInRideUntilReleased()
    {
        var vehicleId = await NewVehicleAsync();
        var rideId = Guid.CreateVersion7();
        (await ReserveAsync(vehicleId, rideId)).EnsureSuccessStatusCode();

        var first = await ConfirmAsync(vehicleId, rideId);
        var second = await ConfirmAsync(vehicleId, rideId);

        first.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        second.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await StatusAsync(vehicleId)).ShouldBe("InRide");
        (await ReleaseAsync(vehicleId, rideId)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await StatusAsync(vehicleId)).ShouldBe("Available");
    }

    [Fact]
    public async Task ConfirmReservation_WhenTheRideReservedNothing_ShouldReturnNotFound()
    {
        var response = await ConfirmAsync(await NewVehicleAsync(), Guid.CreateVersion7());

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ReleaseExpiredReservations_WhenTheDeadlinePasses_ShouldFreeOnlyTheUnconfirmedVehicles()
    {
        var expiringVehicleId = await NewVehicleAsync();
        var expiringRideId = Guid.CreateVersion7();
        (await ReserveAsync(expiringVehicleId, expiringRideId)).EnsureSuccessStatusCode();

        var ridingVehicleId = await NewVehicleAsync();
        var confirmedRideId = Guid.CreateVersion7();
        (await ReserveAsync(ridingVehicleId, confirmedRideId)).EnsureSuccessStatusCode();
        (await ConfirmAsync(ridingVehicleId, confirmedRideId)).EnsureSuccessStatusCode();

        // The clock of the job is the one of the test, so advancing it makes the job run.
        fleetApiFactory.TimeProvider.Advance(TimeSpan.FromMinutes(6));
        await WaitForStatusAsync(expiringVehicleId, "Available");

        (await StatusAsync(ridingVehicleId)).ShouldBe("InRide");
        (await ConfirmAsync(expiringVehicleId, expiringRideId)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ReserveAsync(expiringVehicleId, expiringRideId)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ReserveAsync(expiringVehicleId, Guid.CreateVersion7())).StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    private async Task<Guid> NewVehicleAsync()
    {
        var response = await _operatorClient.PostAsJsonAsync(
            "/api/v1/vehicles",
            new { plate = Guid.NewGuid().ToString("N")[..10], model = "Compact", category = "Economy", energyType = "Electric" },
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
        return await _httpClient.SendAsync(request, Cancellation);
    }

    private Task<HttpResponseMessage> ConfirmAsync(
        Guid vehicleId,
        Guid rideId) =>
        _httpClient.PutAsync($"/api/v1/vehicles/{vehicleId}/reservations/{rideId}/confirmation", null, Cancellation);

    private Task<HttpResponseMessage> ReleaseAsync(
        Guid vehicleId,
        Guid rideId) =>
        _httpClient.DeleteAsync($"/api/v1/vehicles/{vehicleId}/reservations/{rideId}", Cancellation);

    private async Task<string?> StatusAsync(Guid vehicleId)
    {
        var status = await _operatorClient.GetFromJsonAsync<JsonElement>($"/api/v1/vehicles/{vehicleId}/status", Cancellation);
        return status.GetProperty("status").GetString();
    }

    private async Task WaitForStatusAsync(
        Guid vehicleId,
        string expected)
    {
        for (var attempt = 0; attempt < 100 && await StatusAsync(vehicleId) != expected; attempt++)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(100), Cancellation);
        }

        (await StatusAsync(vehicleId)).ShouldBe(expected);
    }

    private async Task<int> ReservationCountAsync(Guid vehicleId)
    {
        await using var scope = fleetApiFactory.Services.CreateAsyncScope();
        var fleetDbContext = scope.ServiceProvider.GetRequiredService<FleetDbContext>();
        return await fleetDbContext.Reservations.CountAsync(reservation => reservation.VehicleId == vehicleId, Cancellation);
    }
}
