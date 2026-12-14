using System.Security.Claims;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Rotamo.Accounts.API.Requests;
using Rotamo.Accounts.Application.Commands.AddPaymentMethod;
using Rotamo.Accounts.Application.Commands.DeleteAccount;
using Rotamo.Accounts.Application.Commands.EnsureAccount;
using Rotamo.Accounts.Application.Commands.RemovePaymentMethod;
using Rotamo.Accounts.Application.Commands.RemovePhoto;
using Rotamo.Accounts.Application.Commands.SetDefaultPaymentMethod;
using Rotamo.Accounts.Application.Commands.SubmitDriverLicense;
using Rotamo.Accounts.Application.Commands.UpdateProfile;
using Rotamo.Accounts.Application.Commands.UploadPhoto;
using Rotamo.Accounts.Application.Constants;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Queries.ListDocuments;
using Rotamo.Accounts.Application.Queries.ListPaymentMethods;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;

namespace Rotamo.Accounts.API.Endpoints;

/// <summary>The routes of the account of the caller.</summary>
internal static class MeEndpoints
{
    // The file plus the multipart framing. The exact size limit of the file is checked by the use case.
    private const long PhotoRequestLimit = UploadLimits.ProfilePhotoBytes + (64 * 1024);
    private const long DriverLicenseRequestLimit = UploadLimits.DriverLicenseScanBytes + (64 * 1024);

    /// <summary>Maps <c>/api/v1/me</c>.</summary>
    /// <param name="app">The route builder.</param>
    /// <returns>The same route builder, for chaining.</returns>
    public static IEndpointRouteBuilder MapMeEndpoints(this IEndpointRouteBuilder app)
    {
        var me = app.MapGroup("/api/v1/me")
            .RequireAuthorization(SecurityPolicies.Account)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        // The account is created from the token on the first call.
        me.MapGet("/", GetAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        me.MapPut("/", UpdateProfileAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        me.MapDelete("/", DeleteAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        var documents = me.MapGroup("/documents");

        documents.MapGet("/", ListDocumentsAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        // Antiforgery protects cookie sessions; these routes take a bearer token only.
        documents.MapPut("/driver-license", SubmitDriverLicenseAsync)
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(DriverLicenseRequestLimit))
            .Accepts<SubmitDriverLicenseRequest>("multipart/form-data")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        var paymentMethods = me.MapGroup("/payment-methods");

        paymentMethods.MapGet("/", ListPaymentMethodsAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        paymentMethods.MapPost("/", AddPaymentMethodAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        paymentMethods.MapPut("/{paymentMethodId:guid}/default", SetDefaultPaymentMethodAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        paymentMethods.MapDelete("/{paymentMethodId:guid}", RemovePaymentMethodAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        me.MapPut("/photo", UploadPhotoAsync)
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(PhotoRequestLimit))
            .Accepts<IFormFile>("multipart/form-data")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        me.MapDelete("/photo", RemovePhotoAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return app;
    }

    private static async Task<Ok<AccountDto>> GetAsync(
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        // A token without a name still has an e-mail, which is the best display name available.
        var email = user.GetEmail();
        var name = user.GetName();
        var displayName = string.IsNullOrWhiteSpace(name) ? email : name;

        var command = new EnsureAccountCommand(user.GetSubjectId(), displayName, email);
        return TypedResults.Ok(await mediator.Send(command, cancellationToken));
    }

    private static async Task<Ok<AccountDto>> UpdateProfileAsync(
        UpdateProfileRequest request,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(
            new UpdateProfileCommand(user.GetSubjectId(), request.Name, request.PhoneNumber),
            cancellationToken));

    private static async Task<NoContent> DeleteAsync(
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteAccountCommand(user.GetSubjectId()), cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<Ok<IReadOnlyList<DocumentDto>>> ListDocumentsAsync(
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new ListDocumentsQuery(user.GetSubjectId()), cancellationToken));

    private static async Task<Ok<DocumentDto>> SubmitDriverLicenseAsync(
        [FromForm] SubmitDriverLicenseRequest request,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        // The scan is optional: without it the stream stays empty and the use case sends nothing to Files.
        await using var scan = request.Scan?.OpenReadStream();
        var scanLength = request.Scan?.Length ?? 0;
        var scanFileName = request.Scan?.FileName;
        var command = new SubmitDriverLicenseCommand(
            user.GetSubjectId(),
            request.Number,
            request.Category,
            request.ExpiresOn,
            scan,
            scanLength,
            scanFileName);

        return TypedResults.Ok(await mediator.Send(command, cancellationToken));
    }

    private static async Task<Ok<IReadOnlyList<PaymentMethodSummaryDto>>> ListPaymentMethodsAsync(
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new ListPaymentMethodsQuery(user.GetSubjectId()), cancellationToken));

    private static async Task<Created<PaymentMethodSummaryDto>> AddPaymentMethodAsync(
        AddPaymentMethodRequest request,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var command = new AddPaymentMethodCommand(user.GetSubjectId(), request.Token, request.Brand, request.LastFour);
        var paymentMethod = await mediator.Send(command, cancellationToken);
        return TypedResults.Created($"/api/v1/me/payment-methods/{paymentMethod.Id}", paymentMethod);
    }

    private static async Task<NoContent> SetDefaultPaymentMethodAsync(
        Guid paymentMethodId,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new SetDefaultPaymentMethodCommand(user.GetSubjectId(), paymentMethodId), cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<NoContent> RemovePaymentMethodAsync(
        Guid paymentMethodId,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new RemovePaymentMethodCommand(user.GetSubjectId(), paymentMethodId), cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<Ok<AccountDto>> UploadPhotoAsync(
        IFormFile photo,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        await using var content = photo.OpenReadStream();
        var command = new UploadPhotoCommand(user.GetSubjectId(), content, photo.Length, photo.FileName);
        return TypedResults.Ok(await mediator.Send(command, cancellationToken));
    }

    private static async Task<Ok<AccountDto>> RemovePhotoAsync(
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new RemovePhotoCommand(user.GetSubjectId()), cancellationToken));
}
