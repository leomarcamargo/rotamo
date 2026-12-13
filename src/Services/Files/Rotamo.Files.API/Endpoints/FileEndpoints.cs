using System.Security.Claims;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Rotamo.Files.API.Requests;
using Rotamo.Files.Application.Commands.ConfirmFile;
using Rotamo.Files.Application.Commands.DeleteFile;
using Rotamo.Files.Application.Commands.DeleteFilesByOwner;
using Rotamo.Files.Application.Commands.UploadFile;
using Rotamo.Files.Application.Dtos;
using Rotamo.Files.Application.Options;
using Rotamo.Files.Application.Queries.GetFile;
using Rotamo.Files.Application.Queries.GetFileUrls;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;

namespace Rotamo.Files.API.Endpoints;

/// <summary>
/// The routes of the stored files. Only services call them, each with a token of its own client and the scope of what it
/// does (ADR 0017). Which folders a client may use is a setting of the folder. The gateway publishes none of them.
/// </summary>
internal static class FileEndpoints
{
    // The largest file plus the multipart framing. The exact size limit of the folder is checked by the use case.
    private const long UploadRequestLimit = FolderPolicyOptions.MaximumAllowedBytes + (64 * 1024);

    /// <summary>Maps <c>/api/v1/files</c>.</summary>
    /// <param name="app">The route builder.</param>
    /// <returns>The same route builder, for chaining.</returns>
    public static IEndpointRouteBuilder MapFileEndpoints(this IEndpointRouteBuilder app)
    {
        var files = app.MapGroup("/api/v1/files")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        // Antiforgery protects cookie sessions; this route takes a bearer token only.
        files.MapPost("/", UploadAsync)
            .RequireAuthorization(Scopes.FilesWrite)
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(UploadRequestLimit))
            .Accepts<IFormFile>("multipart/form-data")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        files.MapGet("/{id:guid}", GetAsync)
            .RequireAuthorization(Scopes.FilesRead)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        files.MapPost("/urls", GetUrlsAsync)
            .RequireAuthorization(Scopes.FilesRead)
            .ProducesValidationProblem();

        files.MapPut("/{id:guid}/confirmation", ConfirmAsync)
            .RequireAuthorization(Scopes.FilesWrite)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        files.MapDelete("/{id:guid}", DeleteAsync)
            .RequireAuthorization(Scopes.FilesDelete)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        // The deletion of an account removes everything it owns in a folder.
        files.MapDelete("/", DeleteByOwnerAsync)
            .RequireAuthorization(Scopes.FilesDelete)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return app;
    }

    private static async Task<Created<FileDto>> UploadAsync(
        [FromForm] string folder,
        [FromForm] Guid ownerId,
        IFormFile file,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        var command = new UploadFileCommand(folder, ownerId, file.FileName, content, user.GetClientId());
        var fileDto = await mediator.Send(command, cancellationToken);

        return TypedResults.Created($"/api/v1/files/{fileDto.Id}", fileDto);
    }

    private static async Task<Ok<FileDto>> GetAsync(
        Guid id,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new GetFileQuery(id, user.GetClientId()), cancellationToken));

    private static async Task<Ok<IReadOnlyList<FileUrlDto>>> GetUrlsAsync(
        GetFileUrlsRequest request,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(
            new GetFileUrlsQuery(request.FileIds ?? [], user.GetClientId()),
            cancellationToken));

    private static async Task<Ok<FileDto>> ConfirmAsync(
        Guid id,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new ConfirmFileCommand(id, user.GetClientId()), cancellationToken));

    private static async Task<NoContent> DeleteAsync(
        Guid id,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteFileCommand(id, user.GetClientId()), cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<NoContent> DeleteByOwnerAsync(
        [FromQuery] Guid ownerId,
        [FromQuery] string folder,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteFilesByOwnerCommand(ownerId, folder, user.GetClientId()), cancellationToken);
        return TypedResults.NoContent();
    }
}
