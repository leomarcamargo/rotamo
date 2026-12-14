using System.Net;
using System.Net.Http.Json;
using Rotamo.Accounts.Domain.Enums;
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
    public async Task ListAccounts_WhenTheCallerIsAnAccount_ShouldReturnForbidden()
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
        body.TryGetProperty("blockReason", out _).ShouldBeFalse();
        (await accountsApiFactory.ReadAccountAsync(accountId))!.Status.ShouldBe(AccountStatus.Blocked);
    }

    [Fact]
    public async Task BlockAccount_WhenTheCallerIsTheAccountItself_ShouldReturnForbidden()
    {
        var accountId = await CreateAccountAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/accounts/{accountId}/block")
        {
            Content = JsonContent.Create(new { reason = "I want to" }),
        };
        request.WithAccount(accountId);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await accountsApiFactory.ReadAccountAsync(accountId))!.Status.ShouldBe(AccountStatus.Active);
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
    }

    [Fact]
    public async Task UnblockAccount_WhenItIsNotBlocked_ShouldReturnConflict()
    {
        var accountId = await CreateAccountAsync();

        var response = await SendAsOperatorAsync(HttpMethod.Post, $"/api/v1/accounts/{accountId}/unblock");

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task BlockAccount_ShouldRecordTheOperatorTheReasonAndTheTime()
    {
        var accountId = await CreateAccountAsync();
        var operatorId = Guid.NewGuid();

        var response = await SendAsOperatorAsync(HttpMethod.Post, $"/api/v1/accounts/{accountId}/block", new { reason = "Unpaid fines" }, operatorId);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var statusChange = (await accountsApiFactory.ReadStatusChangesAsync(accountId)).ShouldHaveSingleItem();
        statusChange.OperatorId.ShouldBe(operatorId);
        statusChange.Reason.ShouldBe("Unpaid fines");
        statusChange.Action.ShouldBe(AccountStatusAction.Blocked);
    }

    [Fact]
    public async Task StatusHistory_AfterBlockUnblockAndBlockAgain_ShouldKeepThreeEntriesMostRecentFirst()
    {
        var accountId = await CreateAccountAsync();
        var firstOperator = Guid.NewGuid();
        var secondOperator = Guid.NewGuid();
        await SendAsOperatorAsync(HttpMethod.Post, $"/api/v1/accounts/{accountId}/block", new { reason = "Unpaid fines" }, firstOperator);
        await SendAsOperatorAsync(HttpMethod.Post, $"/api/v1/accounts/{accountId}/unblock", operatorId: secondOperator);
        await SendAsOperatorAsync(HttpMethod.Post, $"/api/v1/accounts/{accountId}/block", new { reason = "Unpaid again" }, firstOperator);

        var response = await SendAsOperatorAsync(HttpMethod.Get, $"/api/v1/accounts/{accountId}/status-history");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.ReadJsonAsync();
        body.GetProperty("totalCount").GetInt32().ShouldBe(3);
        var items = body.GetProperty("items").EnumerateArray().ToList();
        items.Select(item => item.GetProperty("action").GetString()).ShouldBe(["Blocked", "Unblocked", "Blocked"]);
        items.Select(item => item.GetProperty("reason").GetString()).ShouldBe(["Unpaid again", null, "Unpaid fines"]);
        items.Select(item => item.GetProperty("operatorId").GetGuid()).ShouldBe([firstOperator, secondOperator, firstOperator]);
        items.ShouldAllBe(item => item.GetProperty("occurredAt").ValueKind == System.Text.Json.JsonValueKind.String);
    }

    [Fact]
    public async Task StatusHistory_ShouldBePaged()
    {
        var accountId = await CreateAccountAsync();
        await SendAsOperatorAsync(HttpMethod.Post, $"/api/v1/accounts/{accountId}/block", new { reason = "Unpaid fines" });
        await SendAsOperatorAsync(HttpMethod.Post, $"/api/v1/accounts/{accountId}/unblock");

        var response = await SendAsOperatorAsync(HttpMethod.Get, $"/api/v1/accounts/{accountId}/status-history?page=2&pageSize=1");

        var body = await response.ReadJsonAsync();
        body.GetProperty("totalCount").GetInt32().ShouldBe(2);
        var item = body.GetProperty("items").EnumerateArray().ShouldHaveSingleItem();
        item.GetProperty("action").GetString().ShouldBe("Blocked");
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    public async Task StatusHistory_WhenTheQueryIsNotValid_ShouldReturnBadRequest(string query)
    {
        var accountId = await CreateAccountAsync();

        var response = await SendAsOperatorAsync(HttpMethod.Get, $"/api/v1/accounts/{accountId}/status-history?{query}");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task StatusHistory_WhenTheAccountDoesNotExist_ShouldReturnNotFound()
    {
        var response = await SendAsOperatorAsync(HttpMethod.Get, $"/api/v1/accounts/{Guid.NewGuid()}/status-history");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task StatusHistory_WhenThereIsNoToken_ShouldReturnUnauthorized()
    {
        var response = await _httpClient.GetAsync($"/api/v1/accounts/{Guid.NewGuid()}/status-history", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task StatusHistory_WhenTheCallerIsTheAccountItself_ShouldReturnForbidden()
    {
        var accountId = await CreateAccountAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/accounts/{accountId}/status-history").WithAccount(accountId);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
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
        object? body = null,
        Guid? operatorId = null)
    {
        var caller = operatorId ?? Guid.CreateVersion7();
        using var request = new HttpRequestMessage(method, uri).WithOperator(caller);
        if (body is not null)
            request.Content = JsonContent.Create(body);

        return await _httpClient.SendAsync(request, Cancellation);
    }
}
