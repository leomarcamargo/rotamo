using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Queries.GetAccountContact;
using Rotamo.Accounts.Application.Queries.GetAccountPaymentMethod;
using Rotamo.Accounts.Application.Queries.GetAccountStatus;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;

namespace Rotamo.Accounts.API.Endpoints;

/// <summary>
/// The routes that other services call with a token of their own client. Each one needs the scope that grants exactly
/// that data (ADR 0017), so a user token or a token of another service gets 403.
/// </summary>
internal static class AccountServiceEndpoints
{
    /// <summary>Maps the service routes under <c>/api/v1/accounts/{id}</c>.</summary>
    /// <param name="app">The route builder.</param>
    /// <returns>The same route builder, for chaining.</returns>
    public static IEndpointRouteBuilder MapAccountServiceEndpoints(this IEndpointRouteBuilder app)
    {
        var account = app.MapGroup("/api/v1/accounts/{id:guid}")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        account.MapGet("/payment-method", GetPaymentMethodAsync)
            .RequireAuthorization(Scopes.AccountsPaymentMethodsRead)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        account.MapGet("/contact", GetContactAsync)
            .RequireAuthorization(Scopes.AccountsContactsRead)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        account.MapGet("/status", GetStatusAsync)
            .RequireAuthorization(Scopes.AccountsStatusRead)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Ok<PaymentMethodDto>> GetPaymentMethodAsync(
        Guid id,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new GetAccountPaymentMethodQuery(id), cancellationToken));

    private static async Task<Ok<ContactDto>> GetContactAsync(
        Guid id,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new GetAccountContactQuery(id), cancellationToken));

    private static async Task<Ok<AccountStatusDto>> GetStatusAsync(
        Guid id,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new GetAccountStatusQuery(id), cancellationToken));
}
