using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Rotamo.Application.Core.Pagination;
using Rotamo.Fleet.Application.Commands.ActivateVehicle;
using Rotamo.Fleet.Application.Commands.CreateVehicle;
using Rotamo.Fleet.Application.Commands.PutVehicleInMaintenance;
using Rotamo.Fleet.Application.Commands.RemoveVehiclePhoto;
using Rotamo.Fleet.Application.Commands.UpdateVehicle;
using Rotamo.Fleet.Application.Commands.UploadVehiclePhoto;
using Rotamo.Fleet.Application.Constants;
using Rotamo.Fleet.Application.Dtos;
using Rotamo.Fleet.Application.Queries.GetLatestTelemetry;
using Rotamo.Fleet.Application.Queries.GetVehicleById;
using Rotamo.Fleet.Application.Queries.GetVehicleStatus;
using Rotamo.Fleet.Application.Queries.ListVehicles;
using Rotamo.Fleet.Domain.Enums;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;

namespace Rotamo.Fleet.API.Endpoints;

/// <summary>The vehicle routes.</summary>
internal static class VehicleEndpoints
{
    private const int DefaultPageSize = 20;

    // The photo plus the multipart framing; the limit of the folder itself is checked by Files.
    private const long PhotoRequestLimit = UploadLimits.VehiclePhotoBytes + (64 * 1024);

    /// <summary>Maps <c>/api/v1/vehicles</c>.</summary>
    /// <param name="app">The route builder.</param>
    /// <returns>The same route builder, for chaining.</returns>
    public static IEndpointRouteBuilder MapVehicleEndpoints(this IEndpointRouteBuilder app)
    {
        var vehicles = app.MapGroup("/api/v1/vehicles")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        // The routes of the operator. Telemetry is read by other services with a scope, so it stays outside.
        var operatorRoutes = vehicles.MapGroup(string.Empty)
            .RequireAuthorization(SecurityPolicies.Operator);

        operatorRoutes.MapGet("/", ListAsync)
            .ProducesValidationProblem();

        operatorRoutes.MapGet("/{id:guid}", GetByIdAsync)
            .ProducesProblem(StatusCodes.Status404NotFound);

        operatorRoutes.MapGet("/{id:guid}/status", GetStatusAsync)
            .ProducesProblem(StatusCodes.Status404NotFound);

        vehicles.MapGet("/{id:guid}/telemetry/latest", GetLatestTelemetryAsync)
            .RequireAuthorization(Scopes.FleetTelemetryRead)
            .ProducesProblem(StatusCodes.Status404NotFound);

        operatorRoutes.MapPost("/", CreateAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        operatorRoutes.MapPut("/{id:guid}", UpdateAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        operatorRoutes.MapPost("/{id:guid}/maintenance", PutInMaintenanceAsync)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        operatorRoutes.MapDelete("/{id:guid}/maintenance", ActivateAsync)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        operatorRoutes.MapPut("/{id:guid}/photo", UploadPhotoAsync)
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(PhotoRequestLimit))
            .Accepts<IFormFile>("multipart/form-data")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        operatorRoutes.MapDelete("/{id:guid}/photo", RemovePhotoAsync)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Ok<PagedResult<VehicleDto>>> ListAsync(
        VehicleStatus? status,
        VehicleCategory? category,
        EnergyType? energyType,
        int? page,
        int? pageSize,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var query = new ListVehiclesQuery(status, category, energyType, page ?? 1, pageSize ?? DefaultPageSize);
        return TypedResults.Ok(await mediator.Send(query, cancellationToken));
    }

    private static async Task<Ok<VehicleDto>> GetByIdAsync(
        Guid id,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new GetVehicleByIdQuery(id), cancellationToken));

    private static async Task<Ok<GetVehicleStatusResult>> GetStatusAsync(
        Guid id,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new GetVehicleStatusQuery(id), cancellationToken));

    private static async Task<Ok<TelemetryDto>> GetLatestTelemetryAsync(
        Guid id,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new GetLatestTelemetryQuery(id), cancellationToken));

    private static async Task<Created<VehicleDto>> CreateAsync(
        CreateVehicleCommand command,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var vehicle = await mediator.Send(command, cancellationToken);
        return TypedResults.Created($"/api/v1/vehicles/{vehicle.Id}", vehicle);
    }

    private static async Task<Ok<VehicleDto>> UpdateAsync(
        Guid id,
        UpdateVehicleCommand command,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        // The route says which vehicle; an identifier in the body is ignored.
        TypedResults.Ok(await mediator.Send(command with { Id = id }, cancellationToken));

    private static async Task<Ok<VehicleDto>> PutInMaintenanceAsync(
        Guid id,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new PutVehicleInMaintenanceCommand(id), cancellationToken));

    private static async Task<Ok<VehicleDto>> ActivateAsync(
        Guid id,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new ActivateVehicleCommand(id), cancellationToken));

    private static async Task<Ok<VehicleDto>> UploadPhotoAsync(
        Guid id,
        IFormFile photo,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        await using var content = photo.OpenReadStream();
        var command = new UploadVehiclePhotoCommand(id, content, photo.Length, photo.FileName);
        return TypedResults.Ok(await mediator.Send(command, cancellationToken));
    }

    private static async Task<Ok<VehicleDto>> RemovePhotoAsync(
        Guid id,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new RemoveVehiclePhotoCommand(id), cancellationToken));
}
