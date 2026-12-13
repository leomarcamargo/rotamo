using System.Net;
using Rotamo.Rides.Application.Clients.Fleet;
using Rotamo.Rides.UnitTests.Fakes;
using Shouldly;

namespace Rotamo.Rides.UnitTests.Clients;

public sealed class FleetClientTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task ReserveVehicle_WhenFleetRefusesTheToken_ShouldNameTheTokenInTheError(HttpStatusCode statusCode)
    {
        using var httpClient = new HttpClient(new StubFleetHandler(statusCode)) { BaseAddress = new Uri("http://fleet.test") };
        var fleetClient = new FleetClient(httpClient);

        var exception = await Should.ThrowAsync<HttpRequestException>(
            async () => await fleetClient.ReserveVehicleAsync(Guid.NewGuid(), Guid.NewGuid(), Cancellation));

        exception.StatusCode.ShouldBe(statusCode);
        exception.Message.ShouldContain("rotamo-rides");
    }

    [Fact]
    public async Task ReserveVehicle_WhenFleetFails_ShouldKeepTheStatusCode()
    {
        using var httpClient = new HttpClient(new StubFleetHandler(HttpStatusCode.BadGateway)) { BaseAddress = new Uri("http://fleet.test") };
        var fleetClient = new FleetClient(httpClient);

        var exception = await Should.ThrowAsync<HttpRequestException>(
            async () => await fleetClient.ReserveVehicleAsync(Guid.NewGuid(), Guid.NewGuid(), Cancellation));

        exception.StatusCode.ShouldBe(HttpStatusCode.BadGateway);
    }
}
