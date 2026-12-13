using System.Net;
using System.Net.Http.Json;
using Rotamo.Accounts.IntegrationTests.Extensions;
using Rotamo.Accounts.IntegrationTests.Fixtures;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Shouldly;

namespace Rotamo.Accounts.IntegrationTests.Endpoints;

[Collection(AccountsApiDefinition.Name)]
public sealed class AccountEndpointTests(AccountsApiFactory accountsApiFactory)
{
    private readonly HttpClient _httpClient = accountsApiFactory.CreateClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ListAccounts_WhenThereIsNoToken_ShouldReturnUnauthorized()
    {
        var response = await _httpClient.GetAsync("/api/v1/accounts", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ListAccounts_WhenTheCallerIsARider_ShouldReturnForbidden()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/accounts").WithAccount(Guid.NewGuid());

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ListAccounts_WhenTheCallerIsAServiceWithAnotherScope_ShouldReturnForbidden()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/accounts")
            .WithService(ClientIds.Rides, Scopes.AccountsStatusRead);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ListAccounts_ShouldReturnTheAccountsOfTheStatusPaged()
    {
        var blocked = await CreateAccountAsync();
        await SendAsOperatorAsync(HttpMethod.Post, $"/api/v1/accounts/{blocked}/block", new { reason = "Unpaid fines" });
        var active = await CreateAccountAsync();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/accounts?status=Blocked&page=1&pageSize=100").WithOperator();
        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.ReadJsonAsync();
        var ids = body.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToList();
        ids.ShouldContain(blocked);
        ids.ShouldNotContain(active);
        body.GetProperty("page").GetInt32().ShouldBe(1);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    [InlineData("status=Frozen")]
    public async Task ListAccounts_WhenTheQueryIsNotValid_ShouldReturnBadRequest(string query)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/accounts?{query}").WithOperator();

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetAccount_ShouldReturnTheAccountToTheOperator()
    {
        var accountId = await CreateAccountAsync();

        var response = await SendAsOperatorAsync(HttpMethod.Get, $"/api/v1/accounts/{accountId}");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.ReadJsonAsync();
        body.GetProperty("id").GetGuid().ShouldBe(accountId);
        body.GetProperty("email").GetString().ShouldBe(HttpRequestMessageExtensions.EmailOf(accountId));
    }

    [Fact]
    public async Task GetAccount_WhenItDoesNotExist_ShouldReturnNotFound()
    {
        var response = await SendAsOperatorAsync(HttpMethod.Get, $"/api/v1/accounts/{Guid.NewGuid()}");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task BlockAccount_ShouldBlockItWithTheReason()
    {
        var accountId = await CreateAccountAsync();

        var response = await SendAsOperatorAsync(HttpMethod.Post, $"/api/v1/accounts/{accountId}/block", new { reason = "Unpaid fines" });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.ReadJsonAsync();
        body.GetProperty("status").GetString().ShouldBe("Blocked");
        body.GetProperty("blockReason").GetString().ShouldBe("Unpaid fines");
        (await accountsApiFactory.ReadAccountAsync(accountId))!.Status.ShouldBe(Rotamo.Accounts.Domain.Enums.AccountStatus.Blocked);
    }

    [Fact]
    public async Task BlockAccount_WhenTheCallerIsTheRiderItself_ShouldReturnForbidden()
    {
        var accountId = await CreateAccountAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/accounts/{accountId}/block")
        {
            Content = JsonContent.Create(new { reason = "I want to" }),
        };
        request.WithAccount(accountId);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await accountsApiFactory.ReadAccountAsync(accountId))!.Status.ShouldBe(Rotamo.Accounts.Domain.Enums.AccountStatus.Active);
    }

    [Fact]
    public async Task BlockAccount_WhenItIsAlreadyBlocked_ShouldReturnConflict()
    {
        var accountId = await CreateAccountAsync();
        await SendAsOperatorAsync(HttpMethod.Post, $"/api/v1/accounts/{accountId}/block", new { reason = "Unpaid fines" });

        var response = await SendAsOperatorAsync(HttpMethod.Post, $"/api/v1/accounts/{accountId}/block", new { reason = "Again" });

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task BlockAccount_WhenTheReasonIsMissing_ShouldReturnBadRequestWithTheField()
    {
        var accountId = await CreateAccountAsync();

        var response = await SendAsOperatorAsync(HttpMethod.Post, $"/api/v1/accounts/{accountId}/block", new { reason = " " });

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").TryGetProperty("reason", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task BlockAccount_WhenItDoesNotExist_ShouldReturnNotFound()
    {
        var response = await SendAsOperatorAsync(HttpMethod.Post, $"/api/v1/accounts/{Guid.NewGuid()}/block", new { reason = "Unpaid fines" });

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UnblockAccount_ShouldActivateTheAccountAgain()
    {
        var accountId = await CreateAccountAsync();
        await SendAsOperatorAsync(HttpMethod.Post, $"/api/v1/accounts/{accountId}/block", new { reason = "Unpaid fines" });

        var response = await SendAsOperatorAsync(HttpMethod.Post, $"/api/v1/accounts/{accountId}/unblock");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.ReadJsonAsync();
        body.GetProperty("status").GetString().ShouldBe("Active");
        body.GetProperty("blockReason").ValueKind.ShouldBe(System.Text.Json.JsonValueKind.Null);
    }

    [Fact]
    public async Task UnblockAccount_WhenItIsNotBlocked_ShouldReturnConflict()
    {
        var accountId = await CreateAccountAsync();

        var response = await SendAsOperatorAsync(HttpMethod.Post, $"/api/v1/accounts/{accountId}/unblock");

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict);
    }

    private async Task<Guid> CreateAccountAsync()
    {
        var accountId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me").WithAccount(accountId);
        (await _httpClient.SendAsync(request, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);
        return accountId;
    }

    private async Task<HttpResponseMessage> SendAsOperatorAsync(
        HttpMethod method,
        string uri,
        object? body = null)
    {
        using var request = new HttpRequestMessage(method, uri).WithOperator();
        if (body is not null)
            request.Content = JsonContent.Create(body);

        return await _httpClient.SendAsync(request, Cancellation);
    }
}
