using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Rotamo.Fleet.Application.Commands.ConfirmReservation;
using Rotamo.Fleet.Application.Commands.ReleaseReservation;
using Rotamo.Fleet.Application.Commands.ReserveVehicle;
using Rotamo.Fleet.Application.Dtos;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;

namespace Rotamo.Fleet.API.Endpoints;

/// <summary>The reservation routes, used by the ride lifecycle.</summary>
internal static class ReservationEndpoints
{
    /// <summary>Maps <c>/api/v1/vehicles/{id}/reservations</c>.</summary>
    /// <param name="app">The route builder.</param>
    /// <returns>The same route builder, for chaining.</returns>
    public static IEndpointRouteBuilder MapReservationEndpoints(this IEndpointRouteBuilder app)
    {
        var reservations = app.MapGroup("/api/v1/vehicles/{id:guid}/reservations")
            .RequireAuthorization(Scopes.FleetReservationsWrite)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        reservations.MapPost("/", ReserveAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        reservations.MapPut("/{rideId:guid}/confirmation", ConfirmAsync)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        reservations.MapDelete("/{rideId:guid}", ReleaseAsync)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<Created<ReservationDto>> ReserveAsync(
        Guid id,
        [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var command = new ReserveVehicleCommand(id, idempotencyKey ?? Guid.Empty);
        var reservation = await mediator.Send(command, cancellationToken);

        return TypedResults.Created($"/api/v1/vehicles/{id}/reservations/{reservation.RideId}", reservation);
    }

    private static async Task<NoContent> ConfirmAsync(
        Guid id,
        Guid rideId,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new ConfirmReservationCommand(id, rideId), cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<NoContent> ReleaseAsync(
        Guid id,
        Guid rideId,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new ReleaseReservationCommand(id, rideId), cancellationToken);
        return TypedResults.NoContent();
    }
}
