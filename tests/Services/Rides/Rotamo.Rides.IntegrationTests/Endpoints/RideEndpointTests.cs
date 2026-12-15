using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Medallion.Threading;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Rides.Application.Locking;
using Rotamo.Rides.IntegrationTests.Extensions;
using Rotamo.Rides.IntegrationTests.Fakes;
using Rotamo.Rides.IntegrationTests.Fixtures;
using Rotamo.Rides.TestSupport.Fakes;
using Rotamo.Security.TestSupport.Tokens;
using Shouldly;

namespace Rotamo.Rides.IntegrationTests.Endpoints;

[Collection(RidesApiDefinition.Name)]
public sealed class RideEndpointTests(RidesApiFactory ridesApiFactory)
{
    private readonly HttpClient _httpClient = ridesApiFactory.CreateClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task StartRide_WhenTheVehicleIsAvailable_ShouldReturnAcceptedAndBeReadable()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var accountId = Guid.NewGuid();

        var response = await StartAsync(vehicleId, accountId);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        var id = created.GetProperty("id").GetGuid();
        response.Headers.Location!.ToString().ShouldBe($"/api/v1/rides/{id}");

        var read = await GetJsonAsync($"/api/v1/rides/{id}", accountId);
        read.GetProperty("status").GetString().ShouldBe("Pending");

        var ofVehicle = await GetJsonAsync($"/api/v1/rides/vehicle/{vehicleId}", accountId);
        ofVehicle.EnumerateArray().Select(ride => ride.GetProperty("id").GetGuid()).ShouldBe([id]);
    }

    [Fact]
    public async Task StartRide_WhenTheVehicleHasARideInProgress_ShouldReturnConflict()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        (await StartAsync(vehicleId)).EnsureSuccessStatusCode();

        var response = await StartAsync(vehicleId);

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict);
    }

    [Fact]
    public Task FinishRide_WhenTheRideIsStarted_ShouldFreeTheVehicleAndRejectARepeat() =>
        AssertEndsRideOnceAsync("finish", "Finished");

    [Fact]
    public Task CancelRide_WhenTheRideIsStarted_ShouldFreeTheVehicleAndRejectARepeat() =>
        AssertEndsRideOnceAsync("cancel", "Cancelled");

    private async Task AssertEndsRideOnceAsync(
        string action,
        string status)
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var accountId = Guid.NewGuid();
        var started = await (await StartAsync(vehicleId, accountId)).Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        var rideId = started.GetProperty("id").GetGuid();

        // A ride is finished only once Fleet unlocked its vehicle. It is cancelled in either state.
        await ridesApiFactory.UnlockAsync(rideId);
        var route = $"/api/v1/rides/{rideId}/{action}";

        var response = await PatchAsync(route, accountId);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var ended = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        ended.GetProperty("status").GetString().ShouldBe(status);
        ended.GetProperty("finishedAt").ValueKind.ShouldNotBe(JsonValueKind.Null);
        if (action == "finish")
        {
            // The readings come from the telemetry of Fleet, not from the request.
            ended.GetProperty("odometerKm").GetDecimal().ShouldBe(1000m);
            ended.GetProperty("energyPercent").GetInt32().ShouldBe(80);
        }

        await ShouldBeProblemAsync(await PatchAsync(route, accountId), HttpStatusCode.Conflict);

        // The ride no longer holds the vehicle in Rides. Fleet frees it when it consumes the event, which the fake does here.
        ridesApiFactory.FleetHandler.Free(vehicleId);
        (await StartAsync(vehicleId)).StatusCode.ShouldBe(HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task StartRide_WhenTheVehicleIsUnavailable_ShouldReturnConflict()
    {
        var response = await StartAsync(ridesApiFactory.FleetHandler.AddVehicle("Maintenance"));

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task StartRide_WhenTheVehicleIsLocked_ShouldReturnConflict()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var distributedLockProvider = ridesApiFactory.Services.GetRequiredService<IDistributedLockProvider>();
        var accountId = Guid.NewGuid();
        await using var held = await distributedLockProvider.AcquireLockAsync(RideStartLock.VehicleLockName(vehicleId), cancellationToken: Cancellation);

        var response = await StartAsync(vehicleId, accountId);

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict);
        var ofVehicle = await GetJsonAsync($"/api/v1/rides/vehicle/{vehicleId}", accountId);
        ofVehicle.GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task StartRide_WhenTheAccountIsLocked_ShouldReturnConflict()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var accountId = Guid.NewGuid();
        var distributedLockProvider = ridesApiFactory.Services.GetRequiredService<IDistributedLockProvider>();
        await using var held = await distributedLockProvider.AcquireLockAsync(RideStartLock.AccountLockName(accountId), cancellationToken: Cancellation);

        var response = await StartAsync(vehicleId, accountId);

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict);
        var ofVehicle = await GetJsonAsync($"/api/v1/rides/vehicle/{vehicleId}", accountId);
        ofVehicle.GetArrayLength().ShouldBe(0);
        // The vehicle lock taken first was released again.
        await using var vehicleLock = await distributedLockProvider.TryAcquireLockAsync(RideStartLock.VehicleLockName(vehicleId), cancellationToken: Cancellation);
        vehicleLock.ShouldNotBeNull();
    }

    [Fact]
    public async Task StartRide_WhenALockIsAlreadyLost_ShouldReturnConflictAndCreateNoRide()
    {
        var fakeDistributedLockProvider = new FakeDistributedLockProvider();
        // The handle already reports a lost lock, as if it expired right after being acquired.
        fakeDistributedLockProvider.LoseOnAcquire = true;
        await using var factory = ridesApiFactory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<IDistributedLockProvider>(fakeDistributedLockProvider)));
        using var client = factory.CreateClient();
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var accountId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/rides")
        {
            Content = JsonContent.Create(new { vehicleId }),
        };
        request.WithAccount(accountId);

        var response = await client.SendAsync(request, Cancellation);

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict);
        var ofVehicle = await GetJsonAsync($"/api/v1/rides/vehicle/{vehicleId}", accountId);
        ofVehicle.GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task StartRide_WhenALockIsLostWhileFleetIsBeingCalled_ShouldReturnConflictAndCreateNoRide()
    {
        var fakeDistributedLockProvider = new FakeDistributedLockProvider();
        await using var factory = ridesApiFactory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<IDistributedLockProvider>(fakeDistributedLockProvider)));
        using var client = factory.CreateClient();
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        // The vehicle lock is lost while the call to Fleet is in flight.
        ridesApiFactory.FleetHandler.OnRequest = () => fakeDistributedLockProvider.Handles[0].Lose();
        var accountId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/rides")
        {
            Content = JsonContent.Create(new { vehicleId }),
        };
        request.WithAccount(accountId);

        try
        {
            var response = await client.SendAsync(request, Cancellation);

            await ShouldBeProblemAsync(response, HttpStatusCode.Conflict);
        }
        finally
        {
            ridesApiFactory.FleetHandler.OnRequest = null;
        }

        var ofVehicle = await GetJsonAsync($"/api/v1/rides/vehicle/{vehicleId}", accountId);
        ofVehicle.GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task StartRide_WhenTheVehicleDoesNotExist_ShouldReturnNotFound() => await ShouldBeProblemAsync(await StartAsync(Guid.NewGuid()), HttpStatusCode.NotFound);

    [Fact]
    public async Task StartRide_WhenNoVehicleIsGiven_ShouldReturnBadRequestWithTheField()
    {
        var response = await StartAsync(Guid.Empty);

        var problem = await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest);
        // In English even on a machine with another culture.
        problem.GetProperty("errors").GetProperty("vehicleId")[0].GetString().ShouldBe("'Vehicle Id' must not be empty.");
    }

    [Fact]
    public async Task StartRide_WhenThereIsNoToken_ShouldReturnUnauthorized()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();

        var response = await _httpClient.PostAsJsonAsync("/api/v1/rides", new { vehicleId }, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task StartRide_WhenTheTokenSubjectIsNotAGuid_ShouldReturnBadRequestWithTheField()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/rides")
        {
            Content = JsonContent.Create(new { vehicleId = ridesApiFactory.FleetHandler.AddVehicle() }),
        };
        request.WithToken(TestTokenIssuer.ForSubject("not-a-guid", Audiences.RidesApi, Roles.Account));

        var response = await _httpClient.SendAsync(request, Cancellation);

        var problem = await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest);
        problem.GetProperty("errors").GetProperty("accountId")[0].GetString().ShouldBe("'Account Id' must not be empty.");
    }

    [Fact]
    public async Task StartRide_WhenTheUserIsNotAnAccount_ShouldReturnForbidden()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/rides")
        {
            Content = JsonContent.Create(new { vehicleId = ridesApiFactory.FleetHandler.AddVehicle() }),
        };
        request.WithToken(TestTokenIssuer.ForUser(Guid.NewGuid(), Audiences.RidesApi, Roles.FleetOperator));

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task StartRide_WhenTheTokenIsForAnotherApi_ShouldReturnUnauthorized()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/rides")
        {
            Content = JsonContent.Create(new { vehicleId = ridesApiFactory.FleetHandler.AddVehicle() }),
        };
        request.WithToken(TestTokenIssuer.ForUser(Guid.NewGuid(), Audiences.FleetApi, Roles.Account));

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task StartRide_WhenTheAccountIsBlocked_ShouldReturnForbiddenAndKeepTheVehicle()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var accountId = Guid.NewGuid();
        ridesApiFactory.AccountsHandler.SetStatus(accountId, "Blocked");

        var response = await StartAsync(vehicleId, accountId);

        var problem = await ShouldBeProblemAsync(response, HttpStatusCode.Forbidden);
        problem.GetProperty("detail").GetString().ShouldNotBeNull().ShouldContain("blocked");
        ridesApiFactory.FleetHandler.StatusOf(vehicleId).ShouldBe("Available");
    }

    [Fact]
    public async Task StartRide_WhenTheAccountIsActive_ShouldAskAccountsWithTheStatusScope()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var accountId = Guid.NewGuid();
        ridesApiFactory.AccountsHandler.SetStatus(accountId, "Active");
        ridesApiFactory.TokenProvider.RequestedScopes.Clear();

        var response = await StartAsync(vehicleId, accountId);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        ridesApiFactory.AccountsHandler.LastPath.ShouldBe($"/api/v1/accounts/{accountId}/status");
        ridesApiFactory.TokenProvider.RequestedScopes.ShouldContain($"{Audiences.AccountsApi} {Scopes.AccountsStatusRead}");
    }

    [Fact]
    public async Task StartRide_WhenAccountsIsDown_ShouldReturnServiceUnavailableAndKeepTheVehicle()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        ridesApiFactory.AccountsHandler.Unavailable = true;

        try
        {
            var response = await StartAsync(vehicleId, Guid.NewGuid());

            await ShouldBeProblemAsync(response, HttpStatusCode.ServiceUnavailable);
            ridesApiFactory.FleetHandler.StatusOf(vehicleId).ShouldBe("Available");
        }
        finally
        {
            ridesApiFactory.AccountsHandler.Unavailable = false;
        }
    }

    [Fact]
    public async Task StartRide_ShouldCallFleetWithTheTokenOfTheRidesClientAndTheReservationScope()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        ridesApiFactory.TokenProvider.RequestedScopes.Clear();

        var response = await StartAsync(vehicleId);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        ridesApiFactory.TokenProvider.RequestedScopes.ShouldContain($"{Audiences.FleetApi} {Scopes.FleetReservationsWrite}");
        ridesApiFactory.FleetHandler.LastAuthorization.ShouldBe($"Bearer {FakeClientCredentialsTokenProvider.Token}");
    }

    [Fact]
    public async Task FinishRide_WhenTheRideEndedAndFleetIsDown_ShouldStillReturnConflict()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var accountId = Guid.NewGuid();
        var started = await (await StartAsync(vehicleId, accountId)).Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        var cancel = $"/api/v1/rides/{started.GetProperty("id").GetGuid()}/cancel";
        (await PatchAsync(cancel, accountId)).EnsureSuccessStatusCode();

        // Fleet no longer knows the vehicle, yet the ended ride must answer 409, not 404 or 500.
        ridesApiFactory.FleetHandler.RemoveVehicle(vehicleId);
        var response = await PatchAsync(cancel.Replace("/cancel", "/finish", StringComparison.Ordinal), accountId);

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task StartRide_WhenTheAccountHasARideInProgress_ShouldReturnConflict()
    {
        var accountId = Guid.NewGuid();
        (await StartAsync(ridesApiFactory.FleetHandler.AddVehicle(), accountId)).EnsureSuccessStatusCode();

        var response = await StartAsync(ridesApiFactory.FleetHandler.AddVehicle(), accountId);

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task GetRideById_WhenTheRideDoesNotExist_ShouldReturnNotFound()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/rides/{Guid.NewGuid()}");
        request.WithAccount(Guid.NewGuid());

        var response = await _httpClient.SendAsync(request, Cancellation);

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public Task FinishRide_WhenTheRideDoesNotExist_ShouldReturnNotFound() => AssertMissingRideAsync("finish");

    [Fact]
    public Task CancelRide_WhenTheRideDoesNotExist_ShouldReturnNotFound() => AssertMissingRideAsync("cancel");

    [Theory]
    [InlineData("GET", "")]
    [InlineData("PATCH", "/finish")]
    [InlineData("PATCH", "/cancel")]
    public async Task RideEndpoints_WhenTheRideBelongsToAnotherAccount_ShouldReturnNotFoundAndKeepTheRide(
        string method,
        string suffix)
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle();
        var ownerId = Guid.NewGuid();
        var started = await (await StartAsync(vehicleId, ownerId)).Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        var rideId = started.GetProperty("id").GetGuid();
        using var request = new HttpRequestMessage(new HttpMethod(method), $"/api/v1/rides/{rideId}{suffix}");
        request.WithAccount(Guid.NewGuid());

        var response = await _httpClient.SendAsync(request, Cancellation);

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound);
        var read = await GetJsonAsync($"/api/v1/rides/{rideId}", ownerId);
        read.GetProperty("status").GetString().ShouldBe("Pending");
        ridesApiFactory.FleetHandler.StatusOf(vehicleId).ShouldBe("Reserved");
    }

    [Theory]
    [InlineData("GET", "")]
    [InlineData("GET", "/vehicle/00000000-0000-0000-0000-000000000001")]
    [InlineData("PATCH", "/00000000-0000-0000-0000-000000000001/finish")]
    [InlineData("PATCH", "/00000000-0000-0000-0000-000000000001/cancel")]
    public async Task RideEndpoints_WhenThereIsNoToken_ShouldReturnUnauthorized(
        string method,
        string path)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), $"/api/v1/rides{path}");

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task StartRide_WhenFleetRefusesTheReservation_ShouldReturnTheReasonOfFleet()
    {
        var vehicleId = ridesApiFactory.FleetHandler.AddVehicle("Maintenance");

        var problem = await ShouldBeProblemAsync(await StartAsync(vehicleId), HttpStatusCode.Conflict);

        problem.GetProperty("detail").GetString()!.ShouldContain("is not available");
    }

    private async Task AssertMissingRideAsync(string action)
    {
        var response = await PatchAsync($"/api/v1/rides/{Guid.NewGuid()}/{action}", Guid.NewGuid());

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound);
    }

    private async Task<HttpResponseMessage> StartAsync(
        Guid vehicleId,
        Guid? accountId = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/rides")
        {
            Content = JsonContent.Create(new { vehicleId }),
        };
        request.WithAccount(accountId ?? Guid.NewGuid());

        return await _httpClient.SendAsync(request, Cancellation);
    }

    private async Task<JsonElement> GetJsonAsync(
        string route,
        Guid accountId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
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

    private static async Task<JsonElement> ShouldBeProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode status)
    {
        response.StatusCode.ShouldBe(status);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        problem.GetProperty("status").GetInt32().ShouldBe((int)status);
        return problem;
    }
}
