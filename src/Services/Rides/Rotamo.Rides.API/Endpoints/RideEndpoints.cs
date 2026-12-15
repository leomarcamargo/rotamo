using System.Security.Claims;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Rotamo.Application.Core.Pagination;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;
using Rotamo.Rides.API.Requests;
using Rotamo.Rides.Application.Commands.CancelRide;
using Rotamo.Rides.Application.Commands.FinishRide;
using Rotamo.Rides.Application.Commands.StartRide;
using Rotamo.Rides.Application.Dtos;
using Rotamo.Rides.Application.Queries.GetMyRides;
using Rotamo.Rides.Application.Queries.GetRideById;
using Rotamo.Rides.Application.Queries.GetRidesByVehicle;
using Rotamo.Rides.Domain.Enums;

namespace Rotamo.Rides.API.Endpoints;

/// <summary>The ride routes.</summary>
internal static class RideEndpoints
{
    private const int DefaultPageSize = 20;

    /// <summary>Maps <c>/api/v1/rides</c>.</summary>
    /// <param name="app">The route builder.</param>
    /// <returns>The same route builder, for chaining.</returns>
    public static IEndpointRouteBuilder MapRideEndpoints(this IEndpointRouteBuilder app)
    {
        var rides = app.MapGroup("/api/v1/rides")
            .RequireAuthorization(SecurityPolicies.Account)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        rides.MapGet("/", GetMineAsync)
            .ProducesValidationProblem();

        rides.MapGet("/vehicle/{vehicleId:guid}", GetByVehicleAsync)
            .ProducesValidationProblem();

        rides.MapGet("/{id:guid}", GetByIdAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        rides.MapPost("/", StartAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        rides.MapPatch("/{id:guid}/finish", FinishAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        rides.MapPatch("/{id:guid}/cancel", CancelAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<Ok<PagedResult<RideDto>>> GetMineAsync(
        ClaimsPrincipal user,
        RideStatus? status,
        int? page,
        int? pageSize,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var query = new GetMyRidesQuery(user.GetSubjectId(), status, page ?? 1, pageSize ?? DefaultPageSize);
        return TypedResults.Ok(await mediator.Send(query, cancellationToken));
    }

    private static async Task<Ok<IReadOnlyList<RideDto>>> GetByVehicleAsync(
        Guid vehicleId,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(
            new GetRidesByVehicleQuery(vehicleId, user.GetSubjectId()),
            cancellationToken));

    private static async Task<Ok<RideDto>> GetByIdAsync(
        Guid id,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new GetRideByIdQuery(id, user.GetSubjectId()), cancellationToken));

    private static async Task<Accepted<RideDto>> StartAsync(
        StartRideRequest request,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var command = new StartRideCommand(request.VehicleId, user.GetSubjectId());
        var ride = await mediator.Send(command, cancellationToken);

        // The ride is pending: it starts when Fleet unlocks the vehicle, which the account sees by reading the ride.
        return TypedResults.Accepted($"/api/v1/rides/{ride.Id}", ride);
    }

    private static async Task<Ok<RideDto>> FinishAsync(
        Guid id,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new FinishRideCommand(id, user.GetSubjectId()), cancellationToken));

    private static async Task<Ok<RideDto>> CancelAsync(
        Guid id,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new CancelRideCommand(id, user.GetSubjectId()), cancellationToken));
}
