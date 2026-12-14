using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rotamo.Fleet.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Fleet.IntegrationTests.Endpoints;

[Collection(FleetApiDefinition.Name)]
public sealed class VehicleEndpointTests(FleetApiFactory fleetApiFactory)
{
    private readonly HttpClient _httpClient = fleetApiFactory.CreateOperatorClient();
    private readonly HttpClient _ridesClient = fleetApiFactory.CreateRidesClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CreateVehicle_WhenTheRequestIsValid_ShouldReturnCreatedAndBeReadable()
    {
        var response = await CreateAsync(NewPlate());

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        var id = created.GetProperty("id").GetGuid();
        response.Headers.Location!.ToString().ShouldBe($"/api/v1/vehicles/{id}");

        var read = await _httpClient.GetFromJsonAsync<JsonElement>($"/api/v1/vehicles/{id}", Cancellation);
        read.GetProperty("plate").GetString().ShouldBe(created.GetProperty("plate").GetString());
        read.GetProperty("model").GetString().ShouldBe("Compact");
        read.GetProperty("category").GetString().ShouldBe("Economy");
        read.GetProperty("energyType").GetString().ShouldBe("Electric");
        read.GetProperty("status").GetString().ShouldBe("Available");

        var status = await _httpClient.GetFromJsonAsync<JsonElement>($"/api/v1/vehicles/{id}/status", Cancellation);
        status.GetProperty("status").GetString().ShouldBe("Available");

        var plate = created.GetProperty("plate").GetString();
        var list = await _httpClient.GetFromJsonAsync<JsonElement>("/api/v1/vehicles?pageSize=100", Cancellation);
        list.GetProperty("items").EnumerateArray().ShouldContain(vehicle => vehicle.GetProperty("plate").GetString() == plate);
    }

    [Fact]
    public async Task CreateVehicle_WhenThePlateIsRegistered_ShouldReturnConflict()
    {
        var plate = NewPlate();
        (await CreateAsync(plate)).EnsureSuccessStatusCode();

        var response = await CreateAsync(plate);

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ABCDEFGHIJKLMNOP")]
    public async Task CreateVehicle_WhenThePlateIsInvalid_ShouldReturnBadRequest(string? plate)
    {
        var response = await CreateAsync(plate);

        await ShouldBeInvalidAsync(response, "plate");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("This model name is one character longer than the one hundred that the database column accepts today.X")]
    public async Task CreateVehicle_WhenTheModelIsInvalid_ShouldReturnBadRequest(string? model)
    {
        var response = await _httpClient.PostAsJsonAsync(
            "/api/v1/vehicles",
            new { plate = NewPlate(), model, category = "Economy", energyType = "Electric" },
            Cancellation);

        await ShouldBeInvalidAsync(response, "model");
    }

    [Fact]
    public async Task CreateVehicle_WhenTheCategoryAndEnergyTypeAreUnknown_ShouldReturnBadRequest()
    {
        var response = await _httpClient.PostAsJsonAsync(
            "/api/v1/vehicles",
            new { plate = NewPlate(), model = "Compact", category = 99, energyType = 99 },
            Cancellation);

        await ShouldBeInvalidAsync(response, "category", "energyType");
    }

    [Fact]
    public async Task CreateVehicle_WhenTheCategoryAndEnergyTypeAreLeftOut_ShouldReturnBadRequest()
    {
        var response = await _httpClient.PostAsJsonAsync("/api/v1/vehicles", new { plate = NewPlate(), model = "Compact" }, Cancellation);

        await ShouldBeInvalidAsync(response, "category", "energyType");
    }

    [Fact]
    public async Task GetVehicleById_WhenTheVehicleDoesNotExist_ShouldReturnNotFound()
    {
        var response = await _httpClient.GetAsync($"/api/v1/vehicles/{Guid.NewGuid()}", Cancellation);

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetVehicleStatus_WhenTheVehicleDoesNotExist_ShouldReturnNotFound()
    {
        var response = await _httpClient.GetAsync($"/api/v1/vehicles/{Guid.NewGuid()}/status", Cancellation);

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateVehicle_WhenThePlateIsRegisteredAtOnce_ShouldCreateOnlyOne()
    {
        var plate = NewPlate();

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => CreateAsync(plate)));

        responses.Count(response => response.StatusCode == HttpStatusCode.Created).ShouldBe(1);
        responses.Count(response => response.StatusCode == HttpStatusCode.Conflict).ShouldBe(9);
    }

    [Fact]
    public async Task ListVehicles_WhenFiltersAndAPageAreGiven_ShouldReturnThatPageOfTheMatches()
    {
        // No other test of this class creates premium combustion vehicles.
        foreach (var plate in new[] { "LIST-C", "LIST-A", "LIST-B" })
        {
            (await _httpClient.PostAsJsonAsync(
                "/api/v1/vehicles",
                new { plate, model = "Sedan", category = "Premium", energyType = "Combustion" },
                Cancellation)).EnsureSuccessStatusCode();
        }

        var page = await _httpClient.GetFromJsonAsync<JsonElement>(
            "/api/v1/vehicles?status=Available&category=Premium&energyType=Combustion&page=2&pageSize=2",
            Cancellation);

        page.GetProperty("page").GetInt32().ShouldBe(2);
        page.GetProperty("pageSize").GetInt32().ShouldBe(2);
        page.GetProperty("totalCount").GetInt32().ShouldBe(3);
        page.GetProperty("items").EnumerateArray().Single().GetProperty("plate").GetString().ShouldBe("LIST-C");
    }

    [Theory]
    [InlineData("page=0", "page")]
    [InlineData("pageSize=0", "pageSize")]
    [InlineData("pageSize=101", "pageSize")]
    [InlineData("status=99", "status")]
    public async Task ListVehicles_WhenTheQueryIsInvalid_ShouldReturnBadRequest(
        string query,
        string field)
    {
        var response = await _httpClient.GetAsync($"/api/v1/vehicles?{query}", Cancellation);

        await ShouldBeInvalidAsync(response, field);
    }

    [Fact]
    public async Task UpdateVehicle_WhenTheRequestIsValid_ShouldChangeTheVehicle()
    {
        var id = await CreatedIdAsync();
        var plate = NewPlate();

        var response = await UpdateAsync(id, plate);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var read = await _httpClient.GetFromJsonAsync<JsonElement>($"/api/v1/vehicles/{id}", Cancellation);
        read.GetProperty("plate").GetString().ShouldBe(plate);
        read.GetProperty("model").GetString().ShouldBe("Sedan");
        read.GetProperty("category").GetString().ShouldBe("Comfort");
    }

    [Fact]
    public async Task UpdateVehicle_WhenThePlateBelongsToAnotherVehicle_ShouldReturnConflict()
    {
        var plate = NewPlate();
        (await CreateAsync(plate)).EnsureSuccessStatusCode();
        var id = await CreatedIdAsync();

        var response = await UpdateAsync(id, plate);

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task UpdateVehicle_WhenTheVehicleDoesNotExist_ShouldReturnNotFound()
    {
        var response = await UpdateAsync(Guid.NewGuid(), NewPlate());

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task PutVehicleInMaintenance_ShouldStopOfferingItUntilItIsActivated()
    {
        var id = await CreatedIdAsync();

        var inMaintenance = await _httpClient.PostAsync($"/api/v1/vehicles/{id}/maintenance", null, Cancellation);
        var again = await _httpClient.PostAsync($"/api/v1/vehicles/{id}/maintenance", null, Cancellation);
        var activated = await _httpClient.DeleteAsync($"/api/v1/vehicles/{id}/maintenance", Cancellation);

        (await inMaintenance.Content.ReadFromJsonAsync<JsonElement>(Cancellation))
            .GetProperty("status").GetString().ShouldBe("Maintenance");
        await ShouldBeProblemAsync(again, HttpStatusCode.Conflict);
        (await activated.Content.ReadFromJsonAsync<JsonElement>(Cancellation))
            .GetProperty("status").GetString().ShouldBe("Available");
    }

    [Fact]
    public async Task GetLatestTelemetry_ShouldReturnTheProvisionalReading()
    {
        var id = await CreatedIdAsync();

        var telemetry = await _ridesClient.GetFromJsonAsync<JsonElement>($"/api/v1/vehicles/{id}/telemetry/latest", Cancellation);

        telemetry.GetProperty("vehicleId").GetGuid().ShouldBe(id);
        telemetry.GetProperty("odometerKm").GetDecimal().ShouldBe(1000m);
        telemetry.GetProperty("energyPercent").GetInt32().ShouldBe(80);
    }

    [Fact]
    public async Task GetLatestTelemetry_WhenTheVehicleDoesNotExist_ShouldReturnNotFound()
    {
        var response = await _ridesClient.GetAsync($"/api/v1/vehicles/{Guid.NewGuid()}/telemetry/latest", Cancellation);

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound);
    }

    private async Task<Guid> CreatedIdAsync()
    {
        var response = await CreateAsync(NewPlate());
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation)).GetProperty("id").GetGuid();
    }

    private Task<HttpResponseMessage> UpdateAsync(
        Guid id,
        string plate) =>
        _httpClient.PutAsJsonAsync(
            $"/api/v1/vehicles/{id}",
            new { plate, model = "Sedan", category = "Comfort", energyType = "Electric" },
            Cancellation);

    private static string NewPlate() => Guid.NewGuid().ToString("N")[..10];

    private Task<HttpResponseMessage> CreateAsync(string? plate) =>
        _httpClient.PostAsJsonAsync(
            "/api/v1/vehicles",
            new { plate, model = "Compact", category = "Economy", energyType = "Electric" },
            Cancellation);

    private static async Task ShouldBeInvalidAsync(
        HttpResponseMessage response,
        params string[] fields)
    {
        var problem = await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest);
        foreach (var field in fields)
        {
            problem.GetProperty("errors").TryGetProperty(field, out _).ShouldBeTrue();
        }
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
