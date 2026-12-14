using System.Net;
using Rotamo.Gateway.IntegrationTests.Fixtures;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Tokens;
using Shouldly;

namespace Rotamo.Gateway.IntegrationTests.Endpoints;

[Collection(GatewayDefinition.Name)]
public sealed class RequestSizeTests(GatewayFactory gatewayFactory)
{
    private const int Megabyte = 1024 * 1024;
    private const int Framing = 64 * 1024;

    [Theory]
    [InlineData("/api/v1/me/photo", (2 * Megabyte) + Framing + 1)]
    [InlineData("/api/v1/me/documents/driver-license", (5 * Megabyte) + Framing + 1)]
    [InlineData("/api/v1/rides", Megabyte + 1)]
    [InlineData("/api/v1/me", Megabyte + 1)]
    public async Task Put_WhenTheBodyIsLargerThanTheLimitOfTheRoute_ShouldAnswerPayloadTooLargeWithoutCallingTheService(
        string path,
        int size)
    {
        gatewayFactory.Backend.Clear();

        using var response = await SendAsync(path, size);

        response.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
        gatewayFactory.Backend.Requests.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("/api/v1/me/photo", (2 * Megabyte) + Framing)]
    [InlineData("/api/v1/me/documents/driver-license", 3 * Megabyte)]
    [InlineData("/api/v1/rides", Megabyte)]
    public async Task Put_WhenTheBodyIsWithinTheLimitOfTheRoute_ShouldReachTheService(
        string path,
        int size)
    {
        gatewayFactory.Backend.Clear();

        using var response = await SendAsync(path, size);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        gatewayFactory.Backend.Requests.Count.ShouldBe(1);
    }

    private async Task<HttpResponseMessage> SendAsync(
        string path,
        int size)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, path)
        {
            Content = new ByteArrayContent(new byte[size]),
        };
        request.Headers.Authorization = new("Bearer", TestTokenIssuer.ForUser(Guid.CreateVersion7(), Audiences.AccountsApi, Roles.Account));

        return await gatewayFactory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);
    }
}
