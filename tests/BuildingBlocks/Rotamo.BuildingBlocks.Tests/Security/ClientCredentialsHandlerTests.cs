using Rotamo.BuildingBlocks.Tests.Fakes;
using Rotamo.Infrastructure.CrossCutting.Security.Abstractions;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;
using Rotamo.Infrastructure.CrossCutting.Security.Handlers;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.Security;

public sealed class ClientCredentialsHandlerTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Send_ShouldSetTheBearerTokenOfTheRequestedScope()
    {
        var recordingTokenProvider = new RecordingTokenProvider();
        using var invoker = Invoker(recordingTokenProvider, out var inner);
        using var request = new HttpRequestMessage(HttpMethod.Get, "http://fleet.test/x")
            .WithTokenScope("rotamo-fleet-api", "fleet.telemetry.read");

        await invoker.SendAsync(request, Cancellation);

        recordingTokenProvider.Scopes.ShouldBe(["rotamo-fleet-api fleet.telemetry.read"]);
        inner.Authorization.ShouldBe("Bearer token-for-rotamo-fleet-api fleet.telemetry.read");
    }

    [Fact]
    public async Task Send_WhenTheRequestHasNoScope_ShouldThrowAndSendNothing()
    {
        var recordingTokenProvider = new RecordingTokenProvider();
        using var invoker = Invoker(recordingTokenProvider, out var inner);
        using var request = new HttpRequestMessage(HttpMethod.Get, "http://fleet.test/x");

        await Should.ThrowAsync<InvalidOperationException>(async () => await invoker.SendAsync(request, Cancellation));

        inner.Authorization.ShouldBeNull();
        recordingTokenProvider.Scopes.ShouldBeEmpty();
    }

    [Fact]
    public async Task Send_WhenTheApiAnswersUnauthorized_ShouldDropTheCachedToken()
    {
        var recordingTokenProvider = new RecordingTokenProvider();
        using var invoker = Invoker(recordingTokenProvider, out var inner);
        inner.StatusCode = System.Net.HttpStatusCode.Unauthorized;
        using var request = new HttpRequestMessage(HttpMethod.Get, "http://fleet.test/x")
            .WithTokenScope("rotamo-fleet-api", "fleet.telemetry.read");

        using var response = await invoker.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.Unauthorized);
        recordingTokenProvider.Invalidated.ShouldBe(["rotamo-fleet-api fleet.telemetry.read"]);
    }

    [Fact]
    public async Task Send_WhenTheApiAnswersForbidden_ShouldKeepTheCachedToken()
    {
        var recordingTokenProvider = new RecordingTokenProvider();
        using var invoker = Invoker(recordingTokenProvider, out var inner);
        inner.StatusCode = System.Net.HttpStatusCode.Forbidden;
        using var request = new HttpRequestMessage(HttpMethod.Get, "http://fleet.test/x")
            .WithTokenScope("rotamo-fleet-api", "fleet.telemetry.read");

        using var response = await invoker.SendAsync(request, Cancellation);

        recordingTokenProvider.Invalidated.ShouldBeEmpty();
    }

    private static HttpMessageInvoker Invoker(
        IClientCredentialsTokenProvider clientCredentialsTokenProvider,
        out RecordingInnerHandler inner)
    {
        inner = new RecordingInnerHandler();
        return new HttpMessageInvoker(new ClientCredentialsHandler(clientCredentialsTokenProvider) { InnerHandler = inner });
    }
}
