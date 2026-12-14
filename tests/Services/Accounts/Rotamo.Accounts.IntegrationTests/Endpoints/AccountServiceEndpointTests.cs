using System.Net;
using System.Net.Http.Json;
using Rotamo.Accounts.IntegrationTests.Extensions;
using Rotamo.Accounts.IntegrationTests.Fixtures;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Shouldly;

namespace Rotamo.Accounts.IntegrationTests.Endpoints;

[Collection(AccountsApiDefinition.Name)]
public sealed class AccountServiceEndpointTests(AccountsApiFactory accountsApiFactory)
{
    private readonly HttpClient _httpClient = accountsApiFactory.CreateClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public static TheoryData<string> ServiceRoutes => new()
    {
        "payment-method",
        "contact",
        "status",
    };

    [Theory]
    [MemberData(nameof(ServiceRoutes))]
    public async Task ServiceRoute_WhenThereIsNoToken_ShouldReturnUnauthorized(string route)
    {
        var response = await _httpClient.GetAsync($"/api/v1/accounts/{Guid.NewGuid()}/{route}", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(ServiceRoutes))]
    public async Task ServiceRoute_WhenTheCallerIsAUser_ShouldReturnForbidden(string route)
    {
        var accountId = await CreateAccountAsync();
        using var asAccount = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/accounts/{accountId}/{route}").WithAccount(accountId);
        using var asOperator = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/accounts/{accountId}/{route}").WithOperator();

        (await _httpClient.SendAsync(asAccount, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await _httpClient.SendAsync(asOperator, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("payment-method", ClientIds.Payments, Scopes.AccountsContactsRead)]
    [InlineData("payment-method", ClientIds.Payments, Scopes.AccountsStatusRead)]
    [InlineData("contact", ClientIds.Notifications, Scopes.AccountsPaymentMethodsRead)]
    [InlineData("status", ClientIds.Rides, Scopes.AccountsContactsRead)]
    [InlineData("status", ClientIds.Rides, Scopes.AccountsPaymentMethodsRead)]
    public async Task ServiceRoute_WhenTheTokenHasAnotherScope_ShouldReturnForbidden(
        string route,
        string clientId,
        string scope)
    {
        var accountId = await CreateAccountAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/accounts/{accountId}/{route}").WithService(clientId, scope);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("payment-method", ClientIds.Rides, Scopes.AccountsPaymentMethodsRead)]
    [InlineData("contact", ClientIds.Payments, Scopes.AccountsContactsRead)]
    [InlineData("status", ClientIds.Notifications, Scopes.AccountsStatusRead)]
    public async Task ServiceRoute_WhenTheScopeComesFromAnotherClient_ShouldReturnForbidden(
        string route,
        string clientId,
        string scope)
    {
        var accountId = await CreateAccountAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/accounts/{accountId}/{route}").WithService(clientId, scope);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetPaymentMethod_ShouldReturnTheTokenToPayments()
    {
        var accountId = await CreateAccountAsync();
        await AddPaymentMethodAsync(accountId);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/accounts/{accountId}/payment-method")
            .WithService(ClientIds.Payments, Scopes.AccountsPaymentMethodsRead);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.ReadJsonAsync();
        body.GetProperty("accountId").GetGuid().ShouldBe(accountId);
        body.GetProperty("token").GetString().ShouldBe("tok_visa_4242");
        body.GetProperty("brand").GetString().ShouldBe("Visa");
        body.GetProperty("lastFour").GetString().ShouldBe("4242");
    }

    [Fact]
    public async Task GetPaymentMethod_WhenTheAccountHasSeveral_ShouldReturnTheDefaultOne()
    {
        var accountId = await CreateAccountAsync();
        await AddPaymentMethodAsync(accountId);
        await AddPaymentMethodAsync(accountId, "tok_master_5100", "Mastercard", "5100");
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/accounts/{accountId}/payment-method")
            .WithService(ClientIds.Payments, Scopes.AccountsPaymentMethodsRead);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.ReadJsonAsync()).GetProperty("token").GetString().ShouldBe("tok_visa_4242");
    }

    [Fact]
    public async Task GetPaymentMethod_WhenTheAccountHasNone_ShouldReturnNotFound()
    {
        var accountId = await CreateAccountAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/accounts/{accountId}/payment-method")
            .WithService(ClientIds.Payments, Scopes.AccountsPaymentMethodsRead);

        var response = await _httpClient.SendAsync(request, Cancellation);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetContact_ShouldReturnHowToReachTheAccountToNotifications()
    {
        var accountId = await CreateAccountAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/accounts/{accountId}/contact")
            .WithService(ClientIds.Notifications, Scopes.AccountsContactsRead);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.ReadJsonAsync();
        body.GetProperty("email").GetString().ShouldBe(HttpRequestMessageExtensions.EmailOf(accountId));
        body.GetProperty("name").GetString().ShouldBe("Ana Souza");
    }

    [Fact]
    public async Task GetStatus_ShouldShowTheBlockToRides()
    {
        var accountId = await CreateAccountAsync();

        var before = await GetStatusAsync(accountId);
        using var block = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/accounts/{accountId}/block")
        {
            Content = JsonContent.Create(new { reason = "Unpaid fines" }),
        };
        block.WithOperator();
        await _httpClient.SendAsync(block, Cancellation);
        var after = await GetStatusAsync(accountId);

        before.ShouldBe("Active");
        after.ShouldBe("Blocked");
    }

    [Theory]
    [InlineData("payment-method", ClientIds.Payments, Scopes.AccountsPaymentMethodsRead)]
    [InlineData("contact", ClientIds.Notifications, Scopes.AccountsContactsRead)]
    public async Task ServiceRoute_WhenTheAccountDoesNotExist_ShouldReturnNotFound(
        string route,
        string clientId,
        string scope)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/accounts/{Guid.NewGuid()}/{route}").WithService(clientId, scope);

        var response = await _httpClient.SendAsync(request, Cancellation);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetStatus_WhenTheAccountDoesNotExist_ShouldAnswerThatItIsUnknownInsteadOfNotFound()
    {
        var accountId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/accounts/{accountId}/status")
            .WithService(ClientIds.Rides, Scopes.AccountsStatusRead);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.ReadJsonAsync();
        body.GetProperty("accountId").GetGuid().ShouldBe(accountId);
        body.GetProperty("exists").GetBoolean().ShouldBeFalse();
        body.GetProperty("status").ValueKind.ShouldBe(System.Text.Json.JsonValueKind.Null);
    }

    private async Task<string?> GetStatusAsync(Guid accountId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/accounts/{accountId}/status")
            .WithService(ClientIds.Rides, Scopes.AccountsStatusRead);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.ReadJsonAsync()).GetProperty("status").GetString();
    }

    private async Task<Guid> CreateAccountAsync()
    {
        var accountId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me").WithAccount(accountId);
        (await _httpClient.SendAsync(request, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);
        return accountId;
    }

    private async Task AddPaymentMethodAsync(
        Guid accountId,
        string token = "tok_visa_4242",
        string brand = "Visa",
        string lastFour = "4242")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/me/payment-methods")
        {
            Content = JsonContent.Create(new { token, brand, lastFour }),
        };
        request.WithAccount(accountId);
        (await _httpClient.SendAsync(request, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.Created);
    }
}
