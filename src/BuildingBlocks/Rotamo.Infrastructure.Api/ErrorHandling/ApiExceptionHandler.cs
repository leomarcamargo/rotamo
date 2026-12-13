using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Infrastructure.Api.ErrorHandling;

/// <summary>
/// Turns the expected exceptions into ProblemDetails responses: invalid input is 400, with the errors by field, a
/// missing entity is 404, a refused business rule is 409, a caller who may not do it is 403 and a service that the
/// operation needs but did not answer is 503.
/// </summary>
/// <param name="problemDetailsService">Writes the response body.</param>
internal sealed class ApiExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ProblemDetails? problem = exception switch
        {
            ValidationException validation => new HttpValidationProblemDetails(ErrorsByField(validation))
            {
                Status = StatusCodes.Status400BadRequest,
            },
            EntityNotFoundException => new ProblemDetails { Status = StatusCodes.Status404NotFound, Detail = exception.Message },
            BusinessException => new ProblemDetails { Status = StatusCodes.Status409Conflict, Detail = exception.Message },
            ForbiddenException => new ProblemDetails { Status = StatusCodes.Status403Forbidden, Detail = exception.Message },
            DependencyUnavailableException => new ProblemDetails { Status = StatusCodes.Status503ServiceUnavailable, Detail = exception.Message },
            _ => null,
        };

        if (problem is null)
            return false;

        httpContext.Response.StatusCode = problem.Status!.Value;

        // The status code stands even when the client does not accept a ProblemDetails body.
        await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
        });

        return true;
    }

    // The keys follow the casing of the request body.
    private static Dictionary<string, string[]> ErrorsByField(ValidationException exception) =>
        exception.Errors
            .GroupBy(error => JsonNamingPolicy.CamelCase.ConvertName(error.PropertyName))
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray());
}
