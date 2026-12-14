using Rotamo.Gateway.API.Constants;
using Rotamo.Infrastructure.Core.Correlations;

namespace Rotamo.Gateway.API.Middlewares;

/// <summary>
/// Gives every request a correlation id: the one the caller sent when it is well formed, a new one otherwise. The id is
/// sent to the service behind the route, returned in the response and added to every log line of the request.
/// </summary>
/// <param name="next">The next middleware.</param>
/// <param name="correlationContext">The context that carries the id through the call chain.</param>
/// <param name="logger">The logger.</param>
public sealed class CorrelationIdMiddleware(
    RequestDelegate next,
    ICorrelationContext correlationContext,
    ILogger<CorrelationIdMiddleware> logger)
{
    private const int MaxLength = 64;

    /// <summary>Sets the correlation id of the request and calls the next middleware.</summary>
    /// <param name="context">The HTTP context.</param>
    /// <returns>A task that completes when the request has been handled.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ReadValid(context.Request.Headers[GatewayHeaders.CorrelationId].ToString())
            ?? Guid.CreateVersion7().ToString("N");

        // The header is replaced, so the service never receives a value the gateway did not accept.
        context.Request.Headers[GatewayHeaders.CorrelationId] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[GatewayHeaders.CorrelationId] = correlationId;
            return Task.CompletedTask;
        });

        using var correlationScope = correlationContext.BeginScope(correlationId);
        using var logScope = logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId });

        await next(context);
    }

    /// <summary>Accepts a correlation id of letters, digits, hyphens and underscores, up to 64 characters.</summary>
    /// <param name="value">The value of the header.</param>
    /// <returns>The value, or <see langword="null"/> when it is empty or not well formed.</returns>
    public static string? ReadValid(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaxLength)
            return null;

        var wellFormed = value.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');

        return wellFormed ? value : null;
    }
}
