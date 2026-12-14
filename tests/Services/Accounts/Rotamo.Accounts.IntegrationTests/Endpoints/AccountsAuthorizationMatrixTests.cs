using System.Net;
using Rotamo.Accounts.IntegrationTests.Fixtures;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Extensions;
using Rotamo.Security.TestSupport.Tokens;
using Shouldly;

namespace Rotamo.Accounts.IntegrationTests.Endpoints;

/// <summary>Every route of Accounts with what it asks of the caller. A route without a row fails the coverage test.</summary>
[Collection(AccountsApiDefinition.Name)]
public sealed class AccountsAuthorizationMatrixTests(AccountsApiFactory accountsApiFactory)
{
    private static readonly RouteAccess _account = RouteAccess.ForRoles(Audiences.AccountsApi, Roles.Account);
    private static readonly RouteAccess _operator = RouteAccess.ForRoles(Audiences.AccountsApi, Roles.FleetOperator, Roles.Admin);
    private static readonly RouteAccess _paymentMethods = RouteAccess.ForScope(Audiences.AccountsApi, Scopes.AccountsPaymentMethodsRead, ClientIds.Payments);
    private static readonly RouteAccess _contacts = RouteAccess.ForScope(Audiences.AccountsApi, Scopes.AccountsContactsRead, ClientIds.Notifications);
    private static readonly RouteAccess _status = RouteAccess.ForScope(Audiences.AccountsApi, Scopes.AccountsStatusRead, ClientIds.Rides);

    private static readonly Dictionary<string, RouteAccess> _matrix = new()
    {
        ["GET /api/v1/me"] = _account,
        ["PUT /api/v1/me"] = _account,
        ["DELETE /api/v1/me"] = _account,
        ["GET /api/v1/me/documents"] = _account,
        ["PUT /api/v1/me/documents/driver-license"] = _account,
        ["GET /api/v1/me/payment-methods"] = _account,
        ["POST /api/v1/me/payment-methods"] = _account,
        ["PUT /api/v1/me/payment-methods/{paymentMethodId:guid}/default"] = _account,
        ["DELETE /api/v1/me/payment-methods/{paymentMethodId:guid}"] = _account,
        ["PUT /api/v1/me/photo"] = _account,
        ["DELETE /api/v1/me/photo"] = _account,
        ["GET /api/v1/accounts"] = _operator,
        ["GET /api/v1/accounts/{id:guid}"] = _operator,
        ["GET /api/v1/accounts/{id:guid}/status-history"] = _operator,
        ["GET /api/v1/accounts/{id:guid}/documents"] = _operator,
        ["POST /api/v1/accounts/{id:guid}/block"] = _operator,
        ["POST /api/v1/accounts/{id:guid}/unblock"] = _operator,
        ["GET /api/v1/accounts/{id:guid}/payment-method"] = _paymentMethods,
        ["GET /api/v1/accounts/{id:guid}/contact"] = _contacts,
        ["GET /api/v1/accounts/{id:guid}/status"] = _status,
    };

    public static TheoryData<string> Routes => new(_matrix.Keys);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void Matrix_ShouldCoverEveryRouteOfTheApi()
    {
        var routes = accountsApiFactory.Services.ListApiRoutes();

        routes.ShouldBe([.. _matrix.Keys.Order(StringComparer.Ordinal)]);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Route_WhenThereIsNoToken_ShouldReturnUnauthorized(string routeKey)
    {
        using var client = accountsApiFactory.CreateClient();
        using var request = routeKey.ToRequest();

        using var response = await client.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Route_WhenTheTokenIsForAnotherApi_ShouldReturnUnauthorized(string routeKey)
    {
        using var client = accountsApiFactory.CreateClient();
        using var request = routeKey.ToRequest();
        request.Headers.Authorization = new("Bearer", _matrix[routeKey].AllowedToken(Audiences.BillingApi));

        using var response = await client.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Route_WhenTheCallerLacksTheRoleScopeOrClient_ShouldReturnForbidden(string routeKey)
    {
        using var client = accountsApiFactory.CreateClient();

        foreach (var token in _matrix[routeKey].DeniedTokens())
        {
            using var request = routeKey.ToRequest();
            request.Headers.Authorization = new("Bearer", token);

            using var response = await client.SendAsync(request, Cancellation);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Route_WhenTheCallerMeetsTheRequirement_ShouldPassAuthorization(string routeKey)
    {
        using var client = accountsApiFactory.CreateClient();
        using var request = routeKey.ToRequest();
        request.Headers.Authorization = new("Bearer", _matrix[routeKey].AllowedToken());

        using var response = await client.SendAsync(request, Cancellation);

        // The route is reached: the answer may be 400 or 404 for the empty request, but never 401 or 403.
        response.StatusCode.ShouldNotBe(HttpStatusCode.Unauthorized);
        response.StatusCode.ShouldNotBe(HttpStatusCode.Forbidden);
    }
}
