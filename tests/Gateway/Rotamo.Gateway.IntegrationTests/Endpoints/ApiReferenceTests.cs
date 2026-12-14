using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Rotamo.Gateway.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Gateway.IntegrationTests.Endpoints;

[Collection(GatewayDefinition.Name)]
public sealed class ApiReferenceTests(GatewayFactory gatewayFactory)
{
    [Fact]
    public async Task GetScalar_WhenTheReferenceIsEnabled_ShouldServeThePageWithoutAToken()
    {
        using var response = await gatewayFactory.CreateClient().GetAsync("/scalar/accounts", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("accounts")]
    [InlineData("fleet")]
    [InlineData("rides")]
    public async Task GetDocument_WhenTheServiceIsListed_ShouldReturnItsDocumentWithTheAddressOfTheGateway(string name)
    {
        using var response = await gatewayFactory.CreateClient().GetAsync($"/openapi/{name}.json", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        document.RootElement.GetProperty("servers")[0].GetProperty("url").GetString().ShouldBe("http://localhost:5000");
    }

    [Theory]
    [InlineData("files")]
    [InlineData("billing")]
    public async Task GetDocument_WhenTheServiceIsNotListed_ShouldAnswerNotFound(string name)
    {
        using var response = await gatewayFactory.CreateClient().GetAsync($"/openapi/{name}.json", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("/scalar/accounts")]
    [InlineData("/openapi/accounts.json")]
    public async Task Get_WhenTheReferenceIsDisabled_ShouldAnswerNotFound(string path)
    {
        using var production = gatewayFactory.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));

        using var response = await production.CreateClient().GetAsync(path, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
