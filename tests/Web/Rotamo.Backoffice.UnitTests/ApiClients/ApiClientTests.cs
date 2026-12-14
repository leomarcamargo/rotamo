using System.Net;
using Rotamo.Backoffice.ApiClients;
using Rotamo.Backoffice.ApiClients.Exceptions;
using Rotamo.Backoffice.Authentication.Constants;
using Rotamo.Backoffice.Authentication.Services;
using Rotamo.Backoffice.UnitTests.Fakes;
using Shouldly;

namespace Rotamo.Backoffice.UnitTests.ApiClients;

public sealed class ApiClientTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Send_WhenTheApiAnswersAValidationProblem_ShouldShowItsMessages()
    {
        var handler = new RecordingHttpMessageHandler(_ => RecordingHttpMessageHandler.JsonResponse(
            HttpStatusCode.BadRequest,
            new { title = "Validation failed", errors = new Dictionary<string, string[]> { ["plate"] = ["The plate is required"] } }));

        var exception = await Should.ThrowAsync<ApiException>(() => CreateClient(handler).GetVehicleAsync(Guid.CreateVersion7(), Cancellation));

        exception.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        exception.Message.ShouldBe("The plate is required");
    }

    [Fact]
    public async Task Send_WhenTheApiAnswersAConflict_ShouldShowItsDetail()
    {
        var handler = new RecordingHttpMessageHandler(_ => RecordingHttpMessageHandler.JsonResponse(
            HttpStatusCode.Conflict,
            new { title = "Conflict", detail = "A vehicle with plate 'ABC' already exists" }));

        var exception = await Should.ThrowAsync<ApiException>(() => CreateClient(handler).GetVehicleAsync(Guid.CreateVersion7(), Cancellation));

        exception.Message.ShouldBe("A vehicle with plate 'ABC' already exists");
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, "You are not allowed")]
    [InlineData(HttpStatusCode.NotFound, "not found")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "did not answer")]
    public async Task Send_WhenTheBodyHasNoProblem_ShouldUseAReadableMessage(
        HttpStatusCode statusCode,
        string expectedText)
    {
        var handler = new RecordingHttpMessageHandler(_ => new HttpResponseMessage(statusCode));

        var exception = await Should.ThrowAsync<ApiException>(() => CreateClient(handler).GetVehicleAsync(Guid.CreateVersion7(), Cancellation));

        exception.Message.ShouldContain(expectedText);
    }

    [Fact]
    public async Task Send_ShouldPutTheSessionOfTheCircuitOnTheRequest()
    {
        string? sessionKey = null;
        var handler = new RecordingHttpMessageHandler(request =>
        {
            request.Options.TryGetValue(SessionRequestOptions.SessionKey, out sessionKey);
            return RecordingHttpMessageHandler.JsonResponse(
                HttpStatusCode.OK,
                new { id = Guid.CreateVersion7(), plate = "ABC", model = "M", category = "Economy", energyType = "Electric", status = "Available", photoUrl = (string?)null });
        });

        await CreateClient(handler, "the-session").GetVehicleAsync(Guid.CreateVersion7(), Cancellation);

        sessionKey.ShouldBe("the-session");
    }

    [Fact]
    public async Task ListVehicles_WhenARowHasAnEnumTheApiCouldNotName_ShouldStillListTheOthers()
    {
        // The API writes the number of a value the enum does not define, for instance a row saved by an older version.
        var handler = new RecordingHttpMessageHandler(_ => RecordingHttpMessageHandler.JsonResponse(
            HttpStatusCode.OK,
            new
            {
                items = new object[]
                {
                    new { id = Guid.CreateVersion7(), plate = "AAA", model = "M", category = "Economy", energyType = "Electric", status = "Available", photoUrl = (string?)null },
                    new { id = Guid.CreateVersion7(), plate = "BBB", model = "M", category = 0, energyType = 0, status = "Available", photoUrl = (string?)null },
                },
                page = 1,
                pageSize = 20,
                totalCount = 2,
            }));

        var page = await CreateClient(handler).ListVehiclesAsync(null, 1, 20, Cancellation);

        page.Items.Select(vehicle => vehicle.Category).ShouldBe(["Economy", "0"]);
        page.Items[1].EnergyType.ShouldBe("0");
    }

    private static FleetApiClient CreateClient(
        HttpMessageHandler handler,
        string? sessionKey = "s") =>
        new(
            new HttpClient(handler) { BaseAddress = new Uri("http://fleet") },
            new CurrentUserSession { SessionKey = sessionKey });
}
