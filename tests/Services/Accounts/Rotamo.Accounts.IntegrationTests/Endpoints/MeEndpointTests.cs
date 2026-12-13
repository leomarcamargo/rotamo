using System.Net;
using System.Net.Http.Json;
using Rotamo.Accounts.Domain.Enums;
using Rotamo.Accounts.IntegrationTests.Extensions;
using Rotamo.Accounts.IntegrationTests.Fixtures;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Tokens;
using Shouldly;

namespace Rotamo.Accounts.IntegrationTests.Endpoints;

[Collection(AccountsApiDefinition.Name)]
public sealed class MeEndpointTests(AccountsApiFactory accountsApiFactory)
{
    private readonly HttpClient _httpClient = accountsApiFactory.CreateClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetMe_WhenThereIsNoToken_ShouldReturnUnauthorized()
    {
        var response = await _httpClient.GetAsync("/api/v1/me", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMe_WhenTheTokenIsForAnotherApi_ShouldReturnUnauthorized()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me");
        request.WithToken(TestTokenIssuer.ForUser(Guid.NewGuid(), Audiences.RidesApi, Roles.Rider));

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMe_WhenTheUserIsAnOperatorWithoutTheRiderRole_ShouldReturnForbidden()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me").WithOperator();

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetMe_WhenAServiceCalls_ShouldReturnForbidden()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me")
            .WithService(ClientIds.Rides, Scopes.AccountsStatusRead);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetMe_WhenItIsTheFirstAccess_ShouldCreateTheAccountFromTheToken()
    {
        var accountId = Guid.NewGuid();

        var response = await GetMeAsync(accountId, "Ana Souza");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.ReadJsonAsync();
        body.GetProperty("id").GetGuid().ShouldBe(accountId);
        body.GetProperty("name").GetString().ShouldBe("Ana Souza");
        body.GetProperty("email").GetString().ShouldBe(HttpRequestMessageExtensions.EmailOf(accountId));
        body.GetProperty("status").GetString().ShouldBe("Active");
        body.GetProperty("driverLicense").ValueKind.ShouldBe(System.Text.Json.JsonValueKind.Null);
        body.GetProperty("photoUrl").ValueKind.ShouldBe(System.Text.Json.JsonValueKind.Null);

        var stored = await accountsApiFactory.ReadAccountAsync(accountId);
        stored.ShouldNotBeNull().Status.ShouldBe(AccountStatus.Active);
    }

    [Fact]
    public async Task GetMe_WhenItIsTheSecondAccess_ShouldReturnTheSameAccountAndKeepWhatTheUserChanged()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId, "Ana Souza");
        await PutAsync(accountId, "/api/v1/me", new { name = "Ana Maria", phoneNumber = "+55 11 91234-5678" });

        var response = await GetMeAsync(accountId, "Name from the token");

        var body = await response.ReadJsonAsync();
        body.GetProperty("name").GetString().ShouldBe("Ana Maria");
        body.GetProperty("phoneNumber").GetString().ShouldBe("+55 11 91234-5678");
    }

    [Fact]
    public async Task GetMe_WhenTheTokenCarriesANewEmail_ShouldUpdateTheEmailAndKeepTheName()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId, "Ana Souza");
        await PutAsync(accountId, "/api/v1/me", new { name = "Ana Maria", phoneNumber = (string?)null });
        var newEmail = $"{accountId:N}.new@demo.rotamo.local";
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me");
        request.WithToken(TestTokenIssuer.ForProfile(accountId, Audiences.AccountsApi, "Ana Souza", newEmail, Roles.Rider));

        var response = await _httpClient.SendAsync(request, Cancellation);

        var body = await response.ReadJsonAsync();
        body.GetProperty("email").GetString().ShouldBe(newEmail);
        body.GetProperty("name").GetString().ShouldBe("Ana Maria");
        (await accountsApiFactory.ReadAccountAsync(accountId))!.Email.ShouldBe(newEmail);
    }

    [Fact]
    public async Task GetMe_WhenTheTokenHasNoName_ShouldUseTheEmailAsTheName()
    {
        var accountId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me");
        request.WithToken(TestTokenIssuer.ForProfile(accountId, Audiences.AccountsApi, string.Empty, HttpRequestMessageExtensions.EmailOf(accountId), Roles.Rider));

        var response = await _httpClient.SendAsync(request, Cancellation);

        var body = await response.ReadJsonAsync();
        body.GetProperty("name").GetString().ShouldBe(HttpRequestMessageExtensions.EmailOf(accountId));
    }

    [Fact]
    public async Task GetMe_WhenTheTokenHasNoEmail_ShouldReturnBadRequestWithTheField()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me");
        request.WithToken(TestTokenIssuer.ForUser(Guid.NewGuid(), Audiences.AccountsApi, Roles.Rider));

        var response = await _httpClient.SendAsync(request, Cancellation);

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").TryGetProperty("email", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task GetMe_WhenTwoFirstAccessesRaceForTheSameAccount_ShouldCreateOneAccountAndAnswerBoth()
    {
        var accountId = Guid.NewGuid();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => GetMeAsync(accountId, "Ana Souza")));

        responses.ShouldAllBe(response => response.StatusCode == HttpStatusCode.OK);
    }

    [Fact]
    public async Task UpdateProfile_ShouldChangeTheNameAndThePhone()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);

        var response = await PutAsync(accountId, "/api/v1/me", new { name = "Ana Maria", phoneNumber = "(11) 91234-5678" });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var stored = await accountsApiFactory.ReadAccountAsync(accountId);
        stored.ShouldNotBeNull().Name.ShouldBe("Ana Maria");
        stored.PhoneNumber.ShouldBe("(11) 91234-5678");
    }

    [Fact]
    public async Task UpdateProfile_WhenThePhoneIsNotAPhone_ShouldReturnBadRequestWithTheField()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);

        var response = await PutAsync(accountId, "/api/v1/me", new { name = "Ana", phoneNumber = "call me" });

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").TryGetProperty("phoneNumber", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task UpdateProfile_WhenTheAccountWasNeverOpened_ShouldReturnNotFound()
    {
        var response = await PutAsync(Guid.NewGuid(), "/api/v1/me", new { name = "Ana", phoneNumber = (string?)null });

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CompleteDriverLicense_ShouldKeepTheLicenceAndMaskTheNumber()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);

        var response = await PutAsync(
            accountId,
            "/api/v1/me/driver-license",
            new { number = "12345678901", category = "b", expiresOn = "2099-01-31" });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var license = (await response.ReadJsonAsync()).GetProperty("driverLicense");
        license.GetProperty("maskedNumber").GetString().ShouldBe("********901");
        license.GetProperty("category").GetString().ShouldBe("B");
        license.GetProperty("expiresOn").GetString().ShouldBe("2099-01-31");
        (await accountsApiFactory.ReadAccountAsync(accountId))!.DriverLicense!.Number.ShouldBe("12345678901");
    }

    [Theory]
    [InlineData("1234", "B", "2099-01-31")]
    [InlineData("12345678901", "Z", "2099-01-31")]
    [InlineData("12345678901", "B", "2000-01-31")]
    public async Task CompleteDriverLicense_WhenTheLicenceIsNotAcceptable_ShouldReturnConflict(
        string number,
        string category,
        string expiresOn)
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);

        var response = await PutAsync(accountId, "/api/v1/me/driver-license", new { number, category, expiresOn });

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict);
        (await accountsApiFactory.ReadAccountAsync(accountId))!.DriverLicense.ShouldBeNull();
    }

    [Fact]
    public async Task SetPaymentMethod_ShouldKeepTheTokenAndNotReturnIt()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);

        var response = await PutAsync(
            accountId,
            "/api/v1/me/payment-method",
            new { token = "tok_visa_4242", brand = "Visa", lastFour = "4242" });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var paymentMethod = (await response.ReadJsonAsync()).GetProperty("paymentMethod");
        paymentMethod.GetProperty("brand").GetString().ShouldBe("Visa");
        paymentMethod.GetProperty("lastFour").GetString().ShouldBe("4242");
        paymentMethod.TryGetProperty("token", out _).ShouldBeFalse();
        (await accountsApiFactory.ReadAccountAsync(accountId))!.PaymentMethod!.Token.ShouldBe("tok_visa_4242");
    }

    [Fact]
    public async Task SetPaymentMethod_WhenTheTokenIsACardNumber_ShouldReturnConflict()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);

        var response = await PutAsync(
            accountId,
            "/api/v1/me/payment-method",
            new { token = "4242424242424242", brand = "Visa", lastFour = "4242" });

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict);
        (await accountsApiFactory.ReadAccountAsync(accountId))!.PaymentMethod.ShouldBeNull();
    }

    [Fact]
    public async Task DeleteMe_ShouldRemoveTheAccount()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/me").WithAccount(accountId);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await accountsApiFactory.ReadAccountAsync(accountId)).ShouldBeNull();
    }

    [Fact]
    public async Task DeleteMe_WhenTheAccountIsBlocked_ShouldReturnConflictAndKeepTheBlock()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);
        using var block = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/accounts/{accountId}/block")
        {
            Content = JsonContent.Create(new { reason = "Unpaid fines" }),
        };
        block.WithOperator();
        (await _httpClient.SendAsync(block, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);
        using var delete = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/me").WithAccount(accountId);

        var response = await _httpClient.SendAsync(delete, Cancellation);

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict);
        (await accountsApiFactory.ReadAccountAsync(accountId))!.Status.ShouldBe(AccountStatus.Blocked);

        // Opening the profile again must not give a fresh, unblocked account.
        var open = await GetMeAsync(accountId);
        (await open.ReadJsonAsync()).GetProperty("status").GetString().ShouldBe("Blocked");
    }

    [Fact]
    public async Task DeleteMe_WhenTheAccountWasNeverOpened_ShouldReturnNotFound()
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/me").WithAccount(Guid.NewGuid());

        var response = await _httpClient.SendAsync(request, Cancellation);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    private async Task<HttpResponseMessage> GetMeAsync(
        Guid accountId,
        string name = "Ana Souza")
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me").WithAccount(accountId, name);
        return await _httpClient.SendAsync(request, Cancellation);
    }

    private async Task<HttpResponseMessage> PutAsync(
        Guid accountId,
        string uri,
        object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, uri) { Content = JsonContent.Create(body) };
        request.WithAccount(accountId);
        return await _httpClient.SendAsync(request, Cancellation);
    }
}
