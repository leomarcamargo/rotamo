using System.Net;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Rides.Application.Clients.Accounts;
using Rotamo.Rides.UnitTests.Fakes;
using Shouldly;

namespace Rotamo.Rides.UnitTests.Clients;

public sealed class AccountsClientTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task IsBlockedAsync_WhenAccountsDoesNotKnowTheAccount_ShouldReturnFalse()
    {
        using var httpClient = CreateHttpClient(HttpStatusCode.NotFound);
        var accountsClient = new AccountsClient(httpClient);

        var blocked = await accountsClient.IsBlockedAsync(Guid.NewGuid(), Cancellation);

        blocked.ShouldBeFalse();
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task IsBlockedAsync_WhenAccountsRefusesTheToken_ShouldNameTheTokenInTheError(HttpStatusCode statusCode)
    {
        using var httpClient = CreateHttpClient(statusCode);
        var accountsClient = new AccountsClient(httpClient);

        var exception = await Should.ThrowAsync<HttpRequestException>(
            async () => await accountsClient.IsBlockedAsync(Guid.NewGuid(), Cancellation));

        exception.StatusCode.ShouldBe(statusCode);
        exception.Message.ShouldContain("rotamo-rides");
    }

    [Fact]
    public async Task IsBlockedAsync_WhenAccountsFails_ShouldThrowDependencyUnavailable()
    {
        using var httpClient = CreateHttpClient(HttpStatusCode.BadGateway);
        var accountsClient = new AccountsClient(httpClient);

        await Should.ThrowAsync<DependencyUnavailableException>(
            async () => await accountsClient.IsBlockedAsync(Guid.NewGuid(), Cancellation));
    }

    private static HttpClient CreateHttpClient(HttpStatusCode statusCode) =>
        new(new StubFleetHandler(statusCode)) { BaseAddress = new Uri("http://accounts.test") };
}
