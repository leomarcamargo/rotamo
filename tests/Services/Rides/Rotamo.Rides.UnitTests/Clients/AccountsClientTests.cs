using System.Net;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Rides.Application.Clients.Accounts;
using Rotamo.Rides.UnitTests.Fakes;
using Shouldly;

namespace Rotamo.Rides.UnitTests.Clients;

public sealed class AccountsClientTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("""{"accountId":"00000000-0000-0000-0000-000000000001","exists":true,"status":"Blocked"}""", true)]
    [InlineData("""{"accountId":"00000000-0000-0000-0000-000000000001","exists":true,"status":"Active"}""", false)]
    [InlineData("""{"accountId":"00000000-0000-0000-0000-000000000001","exists":false,"status":null}""", false)]
    public async Task IsBlockedAsync_ShouldReadTheStatusFromTheAnswer(
        string json,
        bool expected)
    {
        using var httpClient = CreateHttpClient(HttpStatusCode.OK, json);
        var accountsClient = new AccountsClient(httpClient);

        var blocked = await accountsClient.IsBlockedAsync(Guid.NewGuid(), Cancellation);

        blocked.ShouldBe(expected);
    }

    [Fact]
    public async Task IsBlockedAsync_WhenTheRouteIsNotThere_ShouldThrowDependencyUnavailableInsteadOfAllowingTheStart()
    {
        // A 404 is a wrong address, not an unknown account: Accounts answers 200 for those.
        using var httpClient = CreateHttpClient(HttpStatusCode.NotFound);
        var accountsClient = new AccountsClient(httpClient);

        await Should.ThrowAsync<DependencyUnavailableException>(
            async () => await accountsClient.IsBlockedAsync(Guid.NewGuid(), Cancellation));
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

    private static HttpClient CreateHttpClient(
        HttpStatusCode statusCode,
        string json) =>
        new(new StubBodyHandler(statusCode, json)) { BaseAddress = new Uri("http://accounts.test") };
}
