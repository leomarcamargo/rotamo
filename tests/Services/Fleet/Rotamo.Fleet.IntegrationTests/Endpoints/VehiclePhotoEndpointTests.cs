using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Rotamo.Fleet.IntegrationTests.Fixtures;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Tokens;
using Shouldly;

namespace Rotamo.Fleet.IntegrationTests.Endpoints;

[Collection(FleetApiDefinition.Name)]
public sealed class VehiclePhotoEndpointTests(FleetApiFactory fleetApiFactory)
{
    private readonly HttpClient _httpClient = fleetApiFactory.CreateOperatorClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task UploadPhoto_WhenTheVehicleExists_ShouldStoreConfirmAndShowIt()
    {
        var id = await CreateVehicleAsync();

        var response = await UploadAsync(id);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var vehicle = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        vehicle.GetProperty("photoUrl").GetString().ShouldStartWith("http://files.test/");
        fleetApiFactory.FilesHandler.Confirmed.Count.ShouldBeGreaterThan(0);

        var read = await _httpClient.GetFromJsonAsync<JsonElement>($"/api/v1/vehicles/{id}", Cancellation);
        read.GetProperty("photoUrl").GetString().ShouldStartWith("http://files.test/");

        var list = await _httpClient.GetFromJsonAsync<JsonElement>("/api/v1/vehicles?pageSize=100", Cancellation);
        list.GetProperty("items").EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == id)
            .GetProperty("photoUrl").GetString().ShouldNotBeNull();
    }

    [Fact]
    public async Task UploadPhoto_WhenThereIsAPreviousPhoto_ShouldDeleteIt()
    {
        var id = await CreateVehicleAsync();
        await UploadAsync(id);
        var first = Guid.Parse((await ReadPhotoUrlAsync(id))![^36..]);

        await UploadAsync(id);

        var second = Guid.Parse((await ReadPhotoUrlAsync(id))![^36..]);
        second.ShouldNotBe(first);
        fleetApiFactory.FilesHandler.Stored.ContainsKey(first).ShouldBeFalse();
        fleetApiFactory.FilesHandler.Stored.ContainsKey(second).ShouldBeTrue();
    }

    [Fact]
    public async Task UploadPhoto_WhenTheVehicleDoesNotExist_ShouldReturnNotFound()
    {
        var response = await UploadAsync(Guid.CreateVersion7());

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UploadPhoto_WhenTheFileIsEmpty_ShouldReturnBadRequest()
    {
        var id = await CreateVehicleAsync();

        var response = await UploadAsync(id, []);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UploadPhoto_WhenTheFileIsOverTheLimit_ShouldReturnBadRequest()
    {
        var id = await CreateVehicleAsync();

        var response = await UploadAsync(id, new byte[(2 * 1024 * 1024) + 1]);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UploadPhoto_WhenFilesRefusesTheTypeOfAFileNamedAsAnImage_ShouldReturnBadRequestAndKeepTheVehicleWithoutPhoto()
    {
        var id = await CreateVehicleAsync();
        fleetApiFactory.FilesHandler.RefusesTheType = true;

        try
        {
            var response = await UploadAsync(id, [0x4D, 0x5A, 0x90, 0x00]);

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await ReadPhotoUrlAsync(id)).ShouldBeNull();
        }
        finally
        {
            fleetApiFactory.FilesHandler.RefusesTheType = false;
        }
    }

    [Fact]
    public async Task UploadPhoto_WhenFilesDoesNotAnswer_ShouldReturnServiceUnavailable()
    {
        var id = await CreateVehicleAsync();
        fleetApiFactory.FilesHandler.IsUnavailable = true;

        try
        {
            var response = await UploadAsync(id);

            response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        }
        finally
        {
            fleetApiFactory.FilesHandler.IsUnavailable = false;
        }
    }

    [Fact]
    public async Task GetVehicle_WhenFilesDoesNotAnswer_ShouldAnswerWithoutThePhotoUrl()
    {
        var id = await CreateVehicleAsync();
        await UploadAsync(id);
        fleetApiFactory.FilesHandler.IsUnavailable = true;

        try
        {
            var response = await _httpClient.GetAsync($"/api/v1/vehicles/{id}", Cancellation);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var vehicle = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
            vehicle.GetProperty("photoUrl").ValueKind.ShouldBe(JsonValueKind.Null);
        }
        finally
        {
            fleetApiFactory.FilesHandler.IsUnavailable = false;
        }
    }

    [Fact]
    public async Task RemovePhoto_WhenTheVehicleHasOne_ShouldClearItAndDeleteTheFile()
    {
        var id = await CreateVehicleAsync();
        await UploadAsync(id);
        var fileId = Guid.Parse((await ReadPhotoUrlAsync(id))![^36..]);

        var response = await _httpClient.DeleteAsync($"/api/v1/vehicles/{id}/photo", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadPhotoUrlAsync(id)).ShouldBeNull();
        fleetApiFactory.FilesHandler.Stored.ContainsKey(fileId).ShouldBeFalse();
    }

    [Fact]
    public async Task RemovePhoto_WhenTheVehicleDoesNotExist_ShouldReturnNotFound()
    {
        var response = await _httpClient.DeleteAsync($"/api/v1/vehicles/{Guid.CreateVersion7()}/photo", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UploadPhoto_WhenTheUserIsAnAccount_ShouldReturnForbidden()
    {
        var token = TestTokenIssuer.ForUser(Guid.CreateVersion7(), Audiences.FleetApi, Roles.Account);
        using var client = fleetApiFactory.CreateClientWithToken(token);

        var response = await client.PutAsync($"/api/v1/vehicles/{Guid.CreateVersion7()}/photo", PhotoForm([1, 2, 3]), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private async Task<Guid> CreateVehicleAsync()
    {
        var plate = Guid.NewGuid().ToString("N")[..10];
        var response = await _httpClient.PostAsJsonAsync(
            "/api/v1/vehicles",
            new { plate, model = "Compact", category = "Economy", energyType = "Electric" },
            Cancellation);
        response.EnsureSuccessStatusCode();

        var vehicle = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        return vehicle.GetProperty("id").GetGuid();
    }

    private async Task<string?> ReadPhotoUrlAsync(Guid id)
    {
        var vehicle = await _httpClient.GetFromJsonAsync<JsonElement>($"/api/v1/vehicles/{id}", Cancellation);
        return vehicle.GetProperty("photoUrl").GetString();
    }

    private Task<HttpResponseMessage> UploadAsync(
        Guid id,
        byte[]? content = null) =>
        _httpClient.PutAsync($"/api/v1/vehicles/{id}/photo", PhotoForm(content ?? [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]), Cancellation);

    private static MultipartFormDataContent PhotoForm(byte[] content)
    {
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");

        return new MultipartFormDataContent { { file, "photo", "car.png" } };
    }
}
