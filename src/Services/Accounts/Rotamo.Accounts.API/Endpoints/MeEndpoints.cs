using System.Security.Claims;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Rotamo.Accounts.API.Requests;
using Rotamo.Accounts.Application.Commands.AddPaymentMethod;
using Rotamo.Accounts.Application.Commands.CompleteDriverLicense;
using Rotamo.Accounts.Application.Commands.DeleteAccount;
using Rotamo.Accounts.Application.Commands.EnsureAccount;
using Rotamo.Accounts.Application.Commands.RemovePaymentMethod;
using Rotamo.Accounts.Application.Commands.RemovePhoto;
using Rotamo.Accounts.Application.Commands.SetDefaultPaymentMethod;
using Rotamo.Accounts.Application.Commands.UpdateProfile;
using Rotamo.Accounts.Application.Commands.UploadPhoto;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Options;
using Rotamo.Accounts.Application.Queries.ListPaymentMethods;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;

namespace Rotamo.Accounts.API.Endpoints;

/// <summary>The routes of the account of the caller.</summary>
internal static class MeEndpoints
{
    // The photo plus the multipart framing. The exact size limit of the photo is checked by the use case.
    private const long PhotoRequestLimit = PhotoOptions.MaximumAllowedBytes + (64 * 1024);

    /// <summary>Maps <c>/api/v1/me</c>.</summary>
    /// <param name="app">The route builder.</param>
    /// <returns>The same route builder, for chaining.</returns>
    public static IEndpointRouteBuilder MapMeEndpoints(this IEndpointRouteBuilder app)
    {
        var me = app.MapGroup("/api/v1/me")
            .RequireAuthorization(SecurityPolicies.Rider)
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
            .ProducesProblem(StatusCodes.Status404NotFound);

        me.MapPut("/driver-license", CompleteDriverLicenseAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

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

        // Antiforgery protects cookie sessions; these routes take a bearer token only.
        me.MapPut("/photo", UploadPhotoAsync)
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(PhotoRequestLimit))
            .Accepts<IFormFile>("multipart/form-data")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge);

        me.MapDelete("/photo", RemovePhotoAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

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

    private static async Task<Ok<AccountDto>> CompleteDriverLicenseAsync(
        CompleteDriverLicenseRequest request,
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(
            new CompleteDriverLicenseCommand(user.GetSubjectId(), request.Number, request.Category, request.ExpiresOn),
            cancellationToken));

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
        var command = new UploadPhotoCommand(user.GetSubjectId(), content, photo.Length);
        return TypedResults.Ok(await mediator.Send(command, cancellationToken));
    }

    private static async Task<Ok<AccountDto>> RemovePhotoAsync(
        ClaimsPrincipal user,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(new RemovePhotoCommand(user.GetSubjectId()), cancellationToken));
}
