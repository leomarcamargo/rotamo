using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Application.Core.Messaging.Abstractions;
using Rotamo.Rides.Application.Options;
using Rotamo.Rides.Application.Services;
using Rotamo.Rides.Application.Services.Abstractions;
using Rotamo.Rides.Domain.Abstractions;
using Rotamo.Rides.IntegrationTests.Extensions;
using Rotamo.Rides.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Rides.IntegrationTests.Services;

[Collection(RidesApiDefinition.Name)]
public sealed class PendingRideServiceTests(RidesApiFactory ridesApiFactory)
{
    private readonly HttpClient _httpClient = ridesApiFactory.CreateClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FailAsync_WhenTheRideIsPending_ShouldFailItAndSaveRideFailed()
    {
        var accountId = Guid.NewGuid();
        var rideId = await StartRideAsync(accountId);

        await FailAsync(Guid.CreateVersion7(), rideId, "The unit did not answer");

        (await ReadStatusAsync(rideId, accountId)).ShouldBe("Failed");
        (await ridesApiFactory.OutboxTypesAsync(rideId)).ShouldBe(["ride.requested.v1", "ride.failed.v1"]);
    }

    [Fact]
    public async Task FailAsync_WhenTheMessageIsRepeated_ShouldSaveOneRideFailed()
    {
        var accountId = Guid.NewGuid();
        var rideId = await StartRideAsync(accountId);
        var messageId = Guid.CreateVersion7();

        await FailAsync(messageId, rideId, "The unit did not answer");
        await FailAsync(messageId, rideId, "The unit did not answer");

        (await ridesApiFactory.OutboxTypesAsync(rideId)).ShouldBe(["ride.requested.v1", "ride.failed.v1"]);
    }

    [Fact]
    public async Task StartAsync_WhenTheRideAlreadyFailed_ShouldKeepItFailed()
    {
        var accountId = Guid.NewGuid();
        var rideId = await StartRideAsync(accountId);
        await FailAsync(Guid.CreateVersion7(), rideId, "The unit did not answer");

        // A late VehicleUnlocked, for instance after the timeout: Fleet locks the vehicle again on RideFailed.
        await ridesApiFactory.UnlockAsync(rideId);

        (await ReadStatusAsync(rideId, accountId)).ShouldBe("Failed");
        (await ridesApiFactory.OutboxTypesAsync(rideId)).ShouldBe(["ride.requested.v1", "ride.failed.v1"]);
    }

    [Fact]
    public async Task FailStaleAsync_WhenTheRideStayedPendingTooLong_ShouldFailIt()
    {
        var accountId = Guid.NewGuid();
        var rideId = await StartRideAsync(accountId);

        await using (var scope = ridesApiFactory.Services.CreateAsyncScope())
        {
            var pendingRideService = new PendingRideService(
                scope.ServiceProvider.GetRequiredService<IRideRepository>(),
                scope.ServiceProvider.GetRequiredService<IInbox>(),
                scope.ServiceProvider.GetRequiredService<IOutbox>(),
                Microsoft.Extensions.Options.Options.Create(new PendingRideOptions { Timeout = TimeSpan.FromMilliseconds(1) }),
                TimeProvider.System);
            await Task.Delay(50, Cancellation);

            var failed = await pendingRideService.FailStaleAsync(Cancellation);

            failed.ShouldBeGreaterThanOrEqualTo(1);
        }

        (await ReadStatusAsync(rideId, accountId)).ShouldBe("Failed");
        (await ridesApiFactory.OutboxTypesAsync(rideId)).ShouldBe(["ride.requested.v1", "ride.failed.v1"]);
    }

    [Fact]
    public async Task FailStaleAsync_WhenTheRideIsRecent_ShouldKeepItPending()
    {
        var accountId = Guid.NewGuid();
        var rideId = await StartRideAsync(accountId);

        await using (var scope = ridesApiFactory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<IPendingRideService>().FailStaleAsync(Cancellation);
        }

        (await ReadStatusAsync(rideId, accountId)).ShouldBe("Pending");
    }

    private async Task FailAsync(
        Guid messageId,
        Guid rideId,
        string reason)
    {
        await using var scope = ridesApiFactory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IPendingRideService>().FailAsync(messageId, rideId, reason, Cancellation);
    }

    private async Task<Guid> StartRideAsync(Guid accountId)
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/rides")
        {
            Content = JsonContent.Create(new { vehicleId }),
        };
        request.WithAccount(accountId);
        var response = await _httpClient.SendAsync(request, Cancellation);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation)).GetProperty("id").GetGuid();
    }

    private async Task<string?> ReadStatusAsync(
        Guid rideId,
        Guid accountId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/rides/{rideId}");
        request.WithAccount(accountId);
        var response = await _httpClient.SendAsync(request, Cancellation);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation)).GetProperty("status").GetString();
    }
}
