using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;
using Rotamo.Gateway.API.Constants;
using Rotamo.Gateway.API.Options;
using Yarp.ReverseProxy.Model;

namespace Rotamo.Gateway.API.Middlewares;

/// <summary>
/// Refuses a request whose body is larger than the limit of its route, before it is sent to the service. The limit is
/// the <c>MaxRequestBodyBytes</c> of the route, or <see cref="RequestLimitsOptions.DefaultBodyBytes"/>. A declared
/// length over the limit gets 413 at once; the server also enforces the limit while the body is read.
/// </summary>
/// <param name="next">The next middleware.</param>
/// <param name="requestLimitsOptions">The request size settings.</param>
public sealed class RequestSizeLimitMiddleware(
    RequestDelegate next,
    IOptions<RequestLimitsOptions> requestLimitsOptions)
{
    /// <summary>Applies the limit of the route and calls the next middleware.</summary>
    /// <param name="context">The HTTP context.</param>
    /// <returns>A task that completes when the request has been handled.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        var limit = ResolveLimit(context.GetEndpoint());

        if (context.Request.ContentLength > limit)
        {
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            await context.Response.WriteAsJsonAsync(
                new { title = "The request body is too large.", status = StatusCodes.Status413PayloadTooLarge, limit },
                cancellationToken: context.RequestAborted);
            return;
        }

        var bodySize = context.Features.Get<IHttpMaxRequestBodySizeFeature>();

        if (bodySize is { IsReadOnly: false })
            bodySize.MaxRequestBodySize = limit;

        await next(context);
    }

    private long ResolveLimit(Endpoint? endpoint)
    {
        var metadata = endpoint?.Metadata.GetMetadata<RouteModel>()?.Config.Metadata;
        var configured = metadata?.GetValueOrDefault(RouteMetadataKeys.MaxRequestBodyBytes);
        var parsed = long.TryParse(configured, out var bytes);

        return parsed ? bytes : requestLimitsOptions.Value.DefaultBodyBytes;
    }
}
