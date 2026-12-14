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
    private static readonly object _visa = new { token = "tok_visa_4242", brand = "Visa", lastFour = "4242" };
    private static readonly object _mastercard = new { token = "tok_master_5100", brand = "Mastercard", lastFour = "5100" };
    private static readonly object _elo = new { token = "tok_elo_6362", brand = "Elo", lastFour = "6362" };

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
        request.WithToken(TestTokenIssuer.ForUser(Guid.NewGuid(), Audiences.RidesApi, Roles.Account));

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMe_WhenTheUserIsAnOperatorWithoutTheAccountRole_ShouldReturnForbidden()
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
        body.TryGetProperty("driverLicense", out _).ShouldBeFalse();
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
        request.WithToken(TestTokenIssuer.ForProfile(accountId, Audiences.AccountsApi, "Ana Souza", newEmail, Roles.Account));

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
        request.WithToken(TestTokenIssuer.ForProfile(accountId, Audiences.AccountsApi, string.Empty, HttpRequestMessageExtensions.EmailOf(accountId), Roles.Account));

        var response = await _httpClient.SendAsync(request, Cancellation);

        var body = await response.ReadJsonAsync();
        body.GetProperty("name").GetString().ShouldBe(HttpRequestMessageExtensions.EmailOf(accountId));
    }

    [Fact]
    public async Task GetMe_WhenTheTokenHasNoEmail_ShouldReturnBadRequestWithTheField()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me");
        request.WithToken(TestTokenIssuer.ForUser(Guid.NewGuid(), Audiences.AccountsApi, Roles.Account));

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
    public async Task AddPaymentMethod_ShouldKeepTheTokenAndNotReturnIt()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);

        var response = await SendAsync(accountId, HttpMethod.Post, "/api/v1/me/payment-methods", _visa);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await response.ReadJsonAsync();
        body.GetProperty("brand").GetString().ShouldBe("Visa");
        body.GetProperty("lastFour").GetString().ShouldBe("4242");
        body.TryGetProperty("token", out _).ShouldBeFalse();
        response.Headers.Location!.ToString().ShouldEndWith(body.GetProperty("id").GetGuid().ToString());
        (await accountsApiFactory.ReadPaymentMethodsAsync(accountId)).ShouldHaveSingleItem().Token.ShouldBe("tok_visa_4242");
    }

    [Fact]
    public async Task AddPaymentMethod_WhenTheTokenIsACardNumber_ShouldReturnConflict()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);

        var response = await SendAsync(
            accountId,
            HttpMethod.Post,
            "/api/v1/me/payment-methods",
            new { token = "4242424242424242", brand = "Visa", lastFour = "4242" });

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict);
        (await accountsApiFactory.ReadPaymentMethodsAsync(accountId)).ShouldBeEmpty();
    }

    [Fact]
    public async Task AddPaymentMethod_WhenTheProfileWasNeverOpened_ShouldReturnNotFound()
    {
        var response = await SendAsync(Guid.NewGuid(), HttpMethod.Post, "/api/v1/me/payment-methods", _visa);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ListPaymentMethods_WhenThereIsNoToken_ShouldReturnUnauthorized()
    {
        var response = await _httpClient.GetAsync("/api/v1/me/payment-methods", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AddPaymentMethod_WhenThereAreSeveral_ShouldKeepExactlyOneDefaultAndListItFirst()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);
        var first = await AddPaymentMethodAsync(accountId, _visa);
        await AddPaymentMethodAsync(accountId, _mastercard);

        var response = await SendAsync(accountId, HttpMethod.Get, "/api/v1/me/payment-methods");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var items = (await response.ReadJsonAsync()).EnumerateArray().ToList();
        items.Count.ShouldBe(2);
        items.Count(item => item.GetProperty("isDefault").GetBoolean()).ShouldBe(1);
        items[0].GetProperty("id").GetGuid().ShouldBe(first);
        items[0].GetProperty("isDefault").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task SetDefaultPaymentMethod_ShouldMoveTheDefault()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);
        var first = await AddPaymentMethodAsync(accountId, _visa);
        var second = await AddPaymentMethodAsync(accountId, _mastercard);

        var response = await SendAsync(accountId, HttpMethod.Put, $"/api/v1/me/payment-methods/{second}/default");

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var stored = await accountsApiFactory.ReadPaymentMethodsAsync(accountId);
        stored.Single(paymentMethod => paymentMethod.IsDefault).Id.ShouldBe(second);
        stored.Single(paymentMethod => paymentMethod.Id == first).IsDefault.ShouldBeFalse();
    }

    [Fact]
    public async Task SetDefaultPaymentMethod_WhenItBelongsToAnotherAccount_ShouldReturnNotFoundAndChangeNothing()
    {
        var accountId = Guid.NewGuid();
        var otherAccountId = Guid.NewGuid();
        await GetMeAsync(accountId);
        await GetMeAsync(otherAccountId);
        await AddPaymentMethodAsync(accountId, _visa);
        var foreign = await AddPaymentMethodAsync(otherAccountId, _mastercard);

        var response = await SendAsync(accountId, HttpMethod.Put, $"/api/v1/me/payment-methods/{foreign}/default");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
        (await accountsApiFactory.ReadPaymentMethodsAsync(accountId)).Single().IsDefault.ShouldBeTrue();
        (await accountsApiFactory.ReadPaymentMethodsAsync(otherAccountId)).Single().IsDefault.ShouldBeTrue();
    }

    [Fact]
    public async Task RemovePaymentMethod_WhenItIsTheDefault_ShouldPromoteTheOldestThatRemains()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);
        var first = await AddPaymentMethodAsync(accountId, _visa);
        var second = await AddPaymentMethodAsync(accountId, _mastercard);
        await AddPaymentMethodAsync(accountId, _elo);

        var response = await SendAsync(accountId, HttpMethod.Delete, $"/api/v1/me/payment-methods/{first}");

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var stored = await accountsApiFactory.ReadPaymentMethodsAsync(accountId);
        stored.Count.ShouldBe(2);
        stored.Single(paymentMethod => paymentMethod.IsDefault).Id.ShouldBe(second);
    }

    [Fact]
    public async Task RemovePaymentMethod_WhenItIsNotTheDefault_ShouldKeepTheDefault()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);
        var first = await AddPaymentMethodAsync(accountId, _visa);
        var second = await AddPaymentMethodAsync(accountId, _mastercard);

        var response = await SendAsync(accountId, HttpMethod.Delete, $"/api/v1/me/payment-methods/{second}");

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await accountsApiFactory.ReadPaymentMethodsAsync(accountId)).ShouldHaveSingleItem().Id.ShouldBe(first);
    }

    [Fact]
    public async Task RemovePaymentMethod_WhenItIsTheOnlyOne_ShouldLeaveTheAccountWithNone()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);
        var only = await AddPaymentMethodAsync(accountId, _visa);

        var response = await SendAsync(accountId, HttpMethod.Delete, $"/api/v1/me/payment-methods/{only}");

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await accountsApiFactory.ReadPaymentMethodsAsync(accountId)).ShouldBeEmpty();
    }

    [Fact]
    public async Task RemovePaymentMethod_WhenItDoesNotExist_ShouldReturnNotFound()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);

        var response = await SendAsync(accountId, HttpMethod.Delete, $"/api/v1/me/payment-methods/{Guid.NewGuid()}");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteMe_ShouldRemoveItsPaymentMethodsToo()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);
        await AddPaymentMethodAsync(accountId, _visa);

        var response = await SendAsync(accountId, HttpMethod.Delete, "/api/v1/me");

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await accountsApiFactory.ReadPaymentMethodsAsync(accountId)).ShouldBeEmpty();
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

    [Fact]
    public async Task AddPaymentMethod_WhenTheTokenWasAlreadyAdded_ShouldReturnConflictAndKeepOne()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);
        await SendAsync(accountId, HttpMethod.Post, "/api/v1/me/payment-methods", _visa);

        var response = await SendAsync(accountId, HttpMethod.Post, "/api/v1/me/payment-methods", _visa);

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict);
        (await accountsApiFactory.ReadPaymentMethodsAsync(accountId)).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task AddPaymentMethod_WhenTheAccountHoldsTheMaximum_ShouldReturnConflict()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);

        for (var index = 0; index < 5; index++)
        {
            var added = await SendAsync(accountId, HttpMethod.Post, "/api/v1/me/payment-methods", new { token = $"tok_visa_424{index}", brand = "Visa", lastFour = "4242" });
            added.StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        var response = await SendAsync(accountId, HttpMethod.Post, "/api/v1/me/payment-methods", _visa);

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict);
        (await accountsApiFactory.ReadPaymentMethodsAsync(accountId)).Count.ShouldBe(5);
    }

    [Fact]
    public async Task SetDefaultPaymentMethod_ShouldRecordTheChangeOnlyOnTheTwoRowsThatChanged()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);
        await AddPaymentMethodAsync(accountId, _visa);
        var second = await AddPaymentMethodAsync(accountId, _mastercard);
        await AddPaymentMethodAsync(accountId, _elo);

        await SendAsync(accountId, HttpMethod.Put, $"/api/v1/me/payment-methods/{second}/default");

        var methods = await accountsApiFactory.ReadPaymentMethodsAsync(accountId);
        methods.Where(method => method.UpdatedAt is not null).Select(method => method.Id).Order()
            .ShouldBe(new[] { methods[0].Id, second }.Order());
    }

    private async Task<HttpResponseMessage> GetMeAsync(
        Guid accountId,
        string name = "Ana Souza")
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me").WithAccount(accountId, name);
        return await _httpClient.SendAsync(request, Cancellation);
    }

    private async Task<HttpResponseMessage> SendAsync(
        Guid accountId,
        HttpMethod method,
        string uri,
        object? body = null)
    {
        using var request = new HttpRequestMessage(method, uri).WithAccount(accountId);
        if (body is not null)
            request.Content = JsonContent.Create(body);

        return await _httpClient.SendAsync(request, Cancellation);
    }

    private async Task<Guid> AddPaymentMethodAsync(
        Guid accountId,
        object body)
    {
        var response = await SendAsync(accountId, HttpMethod.Post, "/api/v1/me/payment-methods", body);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.ReadJsonAsync()).GetProperty("id").GetGuid();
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
