using System.Net;
using System.Net.Http.Json;
using Rotamo.Accounts.IntegrationTests.Extensions;
using Rotamo.Accounts.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Accounts.IntegrationTests.Endpoints;

/// <summary>Requests that race on the same account, which the database has to keep consistent.</summary>
[Collection(AccountsApiDefinition.Name)]
public sealed class ConcurrencyEndpointTests(AccountsApiFactory accountsApiFactory)
{
    private const int Rounds = 15;

    private readonly HttpClient _httpClient = accountsApiFactory.CreateClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AddAndRemovePaymentMethod_WhenTheyRaceOnTheOnlyDefault_ShouldLeaveExactlyOneDefault()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var accountId = Guid.NewGuid();
            await GetMeAsync(accountId);
            var only = await AddAsync(accountId, "tok_visa_4242");

            // Both requests are built first and released together, so the removal can run between the read and the
            // insert of the addition.
            using var gate = new ManualResetEventSlim(false);
            var add = Task.Run(() => SendAfterAsync(gate, accountId, HttpMethod.Post, "/api/v1/me/payment-methods", new { token = "tok_master_5100", brand = "Mastercard", lastFour = "5100" }), Cancellation);
            var remove = Task.Run(() => SendAfterAsync(gate, accountId, HttpMethod.Delete, $"/api/v1/me/payment-methods/{only}"), Cancellation);
            gate.Set();
            var statuses = await Task.WhenAll(add, remove);

            statuses.ShouldAllBe(status => status == HttpStatusCode.Created || status == HttpStatusCode.NoContent || status == HttpStatusCode.Conflict);

            var methods = await accountsApiFactory.ReadPaymentMethodsAsync(accountId);
            if (methods.Count > 0)
                methods.Count(method => method.IsDefault).ShouldBe(1);
        }
    }

    [Fact]
    public async Task SetDefaultAndRemovePaymentMethod_WhenTheyRaceOnTheSameMethod_ShouldNeverLeaveAnAccountWithoutADefault()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var accountId = Guid.NewGuid();
            await GetMeAsync(accountId);
            await AddAsync(accountId, "tok_visa_4242");
            var second = await AddAsync(accountId, "tok_master_5100");

            using var gate = new ManualResetEventSlim(false);
            var setDefault = Task.Run(() => SendAfterAsync(gate, accountId, HttpMethod.Put, $"/api/v1/me/payment-methods/{second}/default"), Cancellation);
            var remove = Task.Run(() => SendAfterAsync(gate, accountId, HttpMethod.Delete, $"/api/v1/me/payment-methods/{second}"), Cancellation);
            gate.Set();
            await Task.WhenAll(setDefault, remove);

            var methods = await accountsApiFactory.ReadPaymentMethodsAsync(accountId);
            methods.ShouldNotBeEmpty();
            methods.Count(method => method.IsDefault).ShouldBe(1);
        }
    }

    [Fact]
    public async Task AddPaymentMethod_WhenManyAdditionsRaceAtTheLimit_ShouldNeverExceedFiveMethods()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);

        for (var index = 0; index < 3; index++)
            await AddAsync(accountId, $"tok_visa_000{index}");

        using var gate = new ManualResetEventSlim(false);
        var additions = Enumerable.Range(0, 6)
            .Select(index => Task.Run(
                () => SendAfterAsync(gate, accountId, HttpMethod.Post, "/api/v1/me/payment-methods", new { token = $"tok_master_100{index}", brand = "Mastercard", lastFour = "5100" }),
                Cancellation))
            .ToList();

        gate.Set();
        var statuses = await Task.WhenAll(additions);

        statuses.Count(status => status == HttpStatusCode.Created).ShouldBe(2);
        (await accountsApiFactory.ReadPaymentMethodsAsync(accountId)).Count.ShouldBe(5);
    }

    [Fact]
    public async Task BlockAccount_WhenTwoOperatorsBlockTheSameAccountTogether_ShouldAnswerOneOkAndOneConflict()
    {
        var accountId = Guid.NewGuid();
        await GetMeAsync(accountId);

        using var gate = new ManualResetEventSlim(false);
        var first = Task.Run(() => BlockAfterAsync(gate, accountId), Cancellation);
        var second = Task.Run(() => BlockAfterAsync(gate, accountId), Cancellation);
        gate.Set();
        var statuses = await Task.WhenAll(first, second);

        statuses.Count(status => status == HttpStatusCode.OK).ShouldBe(1);
        statuses.Count(status => status == HttpStatusCode.Conflict).ShouldBe(1);
        (await accountsApiFactory.ReadStatusChangesAsync(accountId)).ShouldHaveSingleItem();
    }

    private async Task<HttpStatusCode> BlockAfterAsync(
        ManualResetEventSlim gate,
        Guid accountId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/accounts/{accountId}/block")
        {
            Content = JsonContent.Create(new { reason = "Unpaid fines" }),
        }.WithOperator();

        gate.Wait(Cancellation);
        using var response = await _httpClient.SendAsync(request, Cancellation);
        return response.StatusCode;
    }

    private async Task<HttpStatusCode> SendAfterAsync(
        ManualResetEventSlim gate,
        Guid accountId,
        HttpMethod method,
        string uri,
        object? body = null)
    {
        using var request = new HttpRequestMessage(method, uri).WithAccount(accountId);
        if (body is not null)
            request.Content = JsonContent.Create(body);

        gate.Wait(Cancellation);
        using var response = await _httpClient.SendAsync(request, Cancellation);
        return response.StatusCode;
    }

    private async Task GetMeAsync(Guid accountId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me").WithAccount(accountId);
        (await _httpClient.SendAsync(request, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private async Task<Guid> AddAsync(
        Guid accountId,
        string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/me/payment-methods")
        {
            Content = JsonContent.Create(new { token, brand = "Visa", lastFour = "4242" }),
        }.WithAccount(accountId);

        var response = await _httpClient.SendAsync(request, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.ReadJsonAsync()).GetProperty("id").GetGuid();
    }
}
