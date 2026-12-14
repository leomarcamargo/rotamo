using System.Net;
using Microsoft.Extensions.Time.Testing;
using Rotamo.Backoffice.Authentication.Exceptions;
using Rotamo.Backoffice.Authentication.Options;
using Rotamo.Backoffice.Authentication.Services;
using Rotamo.Backoffice.UnitTests.Fakes;
using Shouldly;

namespace Rotamo.Backoffice.UnitTests.Authentication;

public sealed class KeycloakTokenRefresherTests
{
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero));

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Refresh_WhenKeycloakAnswers_ShouldReturnTheTokensWithTheirExpiry()
    {
        string? sentBody = null;
        var handler = new RecordingHttpMessageHandler(request =>
        {
            sentBody = request.Content!.ReadAsStringAsync(Cancellation).GetAwaiter().GetResult();
            return RecordingHttpMessageHandler.JsonResponse(HttpStatusCode.OK, new Dictionary<string, object>
            {
                ["access_token"] = "new-access",
                ["refresh_token"] = "new-refresh",
                ["expires_in"] = 300,
                ["refresh_expires_in"] = 1800,
            });
        });

        var tokens = await CreateRefresher(handler).RefreshAsync("old-refresh", Cancellation);

        tokens.AccessToken.ShouldBe("new-access");
        tokens.RefreshToken.ShouldBe("new-refresh");
        tokens.AccessTokenExpiresAt.ShouldBe(_timeProvider.GetUtcNow().AddSeconds(300));
        tokens.RefreshTokenExpiresAt.ShouldBe(_timeProvider.GetUtcNow().AddSeconds(1800));
        sentBody.ShouldNotBeNull().ShouldContain("grant_type=refresh_token");
        sentBody.ShouldContain("client_id=rotamo-backoffice");
        sentBody.ShouldContain("refresh_token=old-refresh");
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    public async Task Refresh_WhenKeycloakRefusesTheRefreshToken_ShouldThrowSessionExpired(HttpStatusCode statusCode)
    {
        var handler = new RecordingHttpMessageHandler(_ => RecordingHttpMessageHandler.JsonResponse(statusCode, new { error = "invalid_grant" }));

        await Should.ThrowAsync<SessionExpiredException>(() => CreateRefresher(handler).RefreshAsync("old-refresh", Cancellation));
    }

    [Fact]
    public async Task Refresh_WhenKeycloakFails_ShouldNotEndTheSession()
    {
        var handler = new RecordingHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

        await Should.ThrowAsync<HttpRequestException>(() => CreateRefresher(handler).RefreshAsync("old-refresh", Cancellation));
    }

    private KeycloakTokenRefresher CreateRefresher(HttpMessageHandler handler) =>
        new(
            new FakeHttpClientFactory(handler),
            Microsoft.Extensions.Options.Options.Create(new OidcClientOptions
            {
                TokenEndpoint = "http://keycloak.test/token",
                ClientId = "rotamo-backoffice",
                ClientSecret = "secret",
            }),
            _timeProvider);
}
