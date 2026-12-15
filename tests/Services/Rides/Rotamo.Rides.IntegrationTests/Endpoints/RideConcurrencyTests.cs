using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Rides.Application.Clients.Fleet;
using Rotamo.Rides.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Rides.IntegrationTests.Endpoints;

/// <summary>Proves the single active ride rule under real concurrency, with SQL Server and Redis running.</summary>
[Collection(RidesApiDefinition.Name)]
public sealed class RideConcurrencyTests(RidesApiFactory ridesApiFactory)
{
    private const int ParallelStarts = 50;

    private readonly HttpClient _httpClient = ridesApiFactory.CreateClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task StartRide_WhenManyAccountsStartTheSameVehicleAtOnce_ShouldCreateExactlyOneActiveRide()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var starts = Enumerable.Range(0, ParallelStarts).Select(_ => (vehicleId, Guid.NewGuid())).ToArray();

        var statusCodes = await RideLoad.StartAllAsync(_httpClient, starts, Cancellation);

        statusCodes.Count(code => code == HttpStatusCode.Accepted).ShouldBe(1);
        statusCodes.Count(code => code == HttpStatusCode.Conflict).ShouldBe(ParallelStarts - 1);
        (await RideLoad.CountActiveAsync(ridesApiFactory, vehicleId, null, Cancellation)).ShouldBe(1);
        ridesApiFactory.FleetHandler.StatusOf(vehicleId).ShouldBe("Reserved");
    }

    [Fact]
    public async Task StartRide_WhenOneAccountStartsManyVehiclesAtOnce_ShouldCreateExactlyOneActiveRide()
    {
        var accountId = Guid.NewGuid();
        var vehicleIds = Enumerable.Range(0, ParallelStarts).Select(_ => ridesApiFactory.FleetHandler.AddVehicle()).ToArray();
        var starts = vehicleIds.Select(vehicleId => (vehicleId, accountId)).ToArray();

        var statusCodes = await RideLoad.StartAllAsync(_httpClient, starts, Cancellation);

        statusCodes.Count(code => code == HttpStatusCode.Accepted).ShouldBe(1);
        statusCodes.Count(code => code == HttpStatusCode.Conflict).ShouldBe(ParallelStarts - 1);
        (await RideLoad.CountActiveAsync(ridesApiFactory, null, accountId, Cancellation)).ShouldBe(1);

        // Every refused start gave its vehicle back, so only the vehicle of the winner is held.
        var heldVehicles = vehicleIds.Count(vehicleId => ridesApiFactory.FleetHandler.StatusOf(vehicleId) != "Available");
        heldVehicles.ShouldBe(1);
    }

    [Fact]
    public async Task ReserveVehicle_WhenTheSameIdempotencyKeyIsSentTwice_ShouldNotCreateASecondReservation()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var rideId = Guid.CreateVersion7();
        var createdBefore = ridesApiFactory.FleetHandler.ReservationsCreated;
        await using var scope = ridesApiFactory.Services.CreateAsyncScope();
        var fleetClient = scope.ServiceProvider.GetRequiredService<IFleetClient>();

        await fleetClient.ReserveVehicleAsync(vehicleId, rideId, Cancellation);
        await fleetClient.ReserveVehicleAsync(vehicleId, rideId, Cancellation);

        ridesApiFactory.FleetHandler.ReservationsCreated.ShouldBe(createdBefore + 1);
        ridesApiFactory.FleetHandler.StatusOf(vehicleId).ShouldBe("Reserved");
    }
}
