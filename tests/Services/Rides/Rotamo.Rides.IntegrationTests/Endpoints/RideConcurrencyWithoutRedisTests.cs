using System.Net;
using Rotamo.Rides.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Rides.IntegrationTests.Endpoints;

/// <summary>Proves that the database alone keeps the single active ride rule when Redis goes down.</summary>
public sealed class RideConcurrencyWithoutRedisTests(RidesApiFactory ridesApiFactory) : IClassFixture<RidesApiFactory>
{
    private const int ParallelStarts = 50;

    private readonly HttpClient _httpClient = ridesApiFactory.CreateClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task StartRide_WhenRedisStopsInTheMiddleOfTheTest_ShouldKeepOneActiveRidePerVehicleAndAccount()
    {
        // With Redis up, one ride starts normally and holds its vehicle and its account.
        var heldVehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var heldAccountId = Guid.NewGuid();
        var before = await RideLoad.StartAllAsync(_httpClient, [(heldVehicleId, heldAccountId)], Cancellation);
        before.ShouldBe([HttpStatusCode.Accepted]);

        await ridesApiFactory.StopRedisAsync();

        // Same vehicle: no lock is left to serialize, and the answer is still one ride and 409 for the rest.
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var sameVehicle = Enumerable.Range(0, ParallelStarts).Select(_ => (vehicleId, Guid.NewGuid())).ToArray();
        var vehicleCodes = await RideLoad.StartAllAsync(_httpClient, sameVehicle, Cancellation);

        vehicleCodes.Count(code => code == HttpStatusCode.Accepted).ShouldBe(1, string.Join(',', vehicleCodes.Distinct()));
        vehicleCodes.Count(code => code == HttpStatusCode.Conflict).ShouldBe(ParallelStarts - 1);
        (await RideLoad.CountActiveAsync(ridesApiFactory, vehicleId, null, Cancellation)).ShouldBe(1);

        // Same account: the unique index refuses the losers and their vehicles are given back.
        var accountId = Guid.NewGuid();
        var vehicleIds = Enumerable.Range(0, ParallelStarts).Select(_ => ridesApiFactory.FleetHandler.AddVehicle()).ToArray();
        var sameAccount = vehicleIds.Select(id => (id, accountId)).ToArray();
        var accountCodes = await RideLoad.StartAllAsync(_httpClient, sameAccount, Cancellation);

        accountCodes.Count(code => code == HttpStatusCode.Accepted).ShouldBe(1, string.Join(',', accountCodes.Distinct()));
        accountCodes.Count(code => code == HttpStatusCode.Conflict).ShouldBe(ParallelStarts - 1);
        (await RideLoad.CountActiveAsync(ridesApiFactory, null, accountId, Cancellation)).ShouldBe(1);
        vehicleIds.Count(id => ridesApiFactory.FleetHandler.StatusOf(id) != "Available").ShouldBe(1);

        // The ride that started before the outage still blocks its vehicle and its account.
        var again = await RideLoad.StartAllAsync(
            _httpClient,
            [(heldVehicleId, Guid.NewGuid()), (ridesApiFactory.FleetHandler.AddVehicle(), heldAccountId)],
            Cancellation);
        again.ShouldAllBe(code => code == HttpStatusCode.Conflict);
        (await RideLoad.CountActiveAsync(ridesApiFactory, heldVehicleId, null, Cancellation)).ShouldBe(1);
        (await RideLoad.CountActiveAsync(ridesApiFactory, null, heldAccountId, Cancellation)).ShouldBe(1);
    }
}
