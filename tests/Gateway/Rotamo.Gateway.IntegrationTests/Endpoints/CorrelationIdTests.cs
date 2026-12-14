using Rotamo.Gateway.IntegrationTests.Fixtures;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Tokens;
using Shouldly;

namespace Rotamo.Gateway.IntegrationTests.Endpoints;

[Collection(GatewayDefinition.Name)]
public sealed class CorrelationIdTests(GatewayFactory gatewayFactory)
{
    private const string Header = "X-Correlation-Id";

    [Fact]
    public async Task Get_WhenTheCallerSendsNoCorrelationId_ShouldCreateOneAndPassItToTheServiceAndTheCaller()
    {
        gatewayFactory.Backend.Clear();

        using var response = await SendAsync(correlationId: null);

        var returned = response.Headers.GetValues(Header).Single();
        returned.ShouldNotBeNullOrWhiteSpace();
        gatewayFactory.Backend.Last!.CorrelationId.ShouldBe(returned);
    }

    [Fact]
    public async Task Get_WhenTheCallerSendsAWellFormedCorrelationId_ShouldKeepIt()
    {
        gatewayFactory.Backend.Clear();

        using var response = await SendAsync("client-trace_42");

        response.Headers.GetValues(Header).Single().ShouldBe("client-trace_42");
        gatewayFactory.Backend.Last!.CorrelationId.ShouldBe("client-trace_42");
    }

    [Fact]
    public async Task Get_WhenTheCorrelationIdIsNotWellFormed_ShouldReplaceIt()
    {
        gatewayFactory.Backend.Clear();

        using var response = await SendAsync("bad value; drop table");

        var returned = response.Headers.GetValues(Header).Single();
        returned.ShouldNotBe("bad value; drop table");
        gatewayFactory.Backend.Last!.CorrelationId.ShouldBe(returned);
    }

    [Fact]
    public async Task Get_WhenTheCallerIsNotAuthenticated_ShouldStillReturnACorrelationId()
    {
        using var response = await gatewayFactory.CreateClient().GetAsync("/api/v1/rides", TestContext.Current.CancellationToken);

        response.Headers.GetValues(Header).Single().ShouldNotBeNullOrWhiteSpace();
    }

    private async Task<HttpResponseMessage> SendAsync(string? correlationId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/rides");
        request.Headers.Authorization = new("Bearer", TestTokenIssuer.ForUser(Guid.CreateVersion7(), Audiences.RidesApi, Roles.Account));

        if (correlationId is not null)
            request.Headers.TryAddWithoutValidation(Header, correlationId);

        return await gatewayFactory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);
    }
}
