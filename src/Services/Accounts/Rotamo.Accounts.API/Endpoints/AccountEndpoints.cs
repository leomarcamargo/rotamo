using System.Security.Claims;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Rotamo.Accounts.API.Requests;
using Rotamo.Accounts.Application.Commands.BlockAccount;
using Rotamo.Accounts.Application.Commands.UnblockAccount;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Queries.GetAccountById;
using Rotamo.Accounts.Application.Queries.ListAccounts;
using Rotamo.Accounts.Application.Queries.ListAccountStatusChanges;
using Rotamo.Accounts.Application.Queries.ListDocuments;
using Rotamo.Accounts.Domain.Enums;
using Rotamo.Application.Core.Pagination;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;

namespace Rotamo.Accounts.API.Endpoints;

/// <summary>The routes of the operators, who see and block accounts.</summary>
internal static class AccountEndpoints
{
    private const int DefaultPageSize = 20;

    /// <summary>Maps <c>/api/v1/accounts</c>.</summary>
    /// <param name="app">The route builder.</param>
    /// <returns>The same route builder, for chaining.</returns>
    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        var accounts = app.MapGroup("/api/v1/accounts")
            .RequireAuthorization(SecurityPolicies.Operator)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        accounts.MapGet("/", ListAsync)
            .ProducesValidationProblem();

        accounts.MapGet("/{id:guid}", GetByIdAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        accounts.MapGet("/{id:guid}/status-history", ListStatusHistoryAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        accounts.MapGet("/{id:guid}/documents", ListDocumentsAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        accounts.MapPost("/{id:guid}/block", BlockAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        accounts.MapPost("/{id:guid}/unblock", UnblockAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<Ok<PagedResult<AccountDto>>> ListAsync(
        AccountStatus? status,
        int? page,
        int? pageSize,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var pageNumber = page ?? 1;
        var size = pageSize ?? DefaultPageSize;
        var query = new ListAccountsQuery(status, pageNumber, size);
        return TypedResults.Ok(await mediator.Send(query, cancellationToken));
    }

    private static async Task<Ok<AccountDto>> GetByIdAsync(
        Guid id,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new GetAccountByIdQuery(id), cancellationToken));

    private static async Task<Ok<IReadOnlyList<DocumentDto>>> ListDocumentsAsync(
        Guid id,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new ListDocumentsQuery(id), cancellationToken));

    private static async Task<Ok<PagedResult<AccountStatusChangeDto>>> ListStatusHistoryAsync(
        Guid id,
        int? page,
        int? pageSize,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var pageNumber = page ?? 1;
        var size = pageSize ?? DefaultPageSize;
        var query = new ListAccountStatusChangesQuery(id, pageNumber, size);
        return TypedResults.Ok(await mediator.Send(query, cancellationToken));
    }

    private static async Task<Ok<AccountDto>> BlockAsync(
        Guid id,
        BlockAccountRequest request,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(
            new BlockAccountCommand(id, user.GetSubjectId(), request.Reason),
            cancellationToken));

    private static async Task<Ok<AccountDto>> UnblockAsync(
        Guid id,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new UnblockAccountCommand(id, user.GetSubjectId()), cancellationToken));
}
