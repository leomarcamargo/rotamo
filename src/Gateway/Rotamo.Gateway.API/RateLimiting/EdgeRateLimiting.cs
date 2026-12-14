using System.Threading.RateLimiting;
using Rotamo.Gateway.API.Options;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;

namespace Rotamo.Gateway.API.RateLimiting;

/// <summary>
/// The rate limit of the gateway: a window per signed-in user (the <c>sub</c> of the token) and a window per IP address,
/// both applied to every request. A request that passes the first window and fails the second is refused.
/// </summary>
public static class EdgeRateLimiting
{
    private static readonly string[] _exemptPaths = ["/health", "/alive"];

    /// <summary>Builds the limiter that runs before every request.</summary>
    /// <param name="options">The rate limiting settings.</param>
    /// <returns>The chained limiter.</returns>
    public static PartitionedRateLimiter<HttpContext> CreateLimiter(RateLimitingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var perUser = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        {
            var userId = GetUserId(context);

            return userId is null || IsExempt(context)
                ? RateLimitPartition.GetNoLimiter("anonymous")
                : RateLimitPartition.GetFixedWindowLimiter(userId, _ => Window(options.UserPermitLimit, options.Window));
        });

        var perIp = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        {
            if (IsExempt(context))
                return RateLimitPartition.GetNoLimiter("exempt");

            var ipAddress = GetIpAddress(context);

            return RateLimitPartition.GetFixedWindowLimiter(ipAddress, _ => Window(options.IpPermitLimit, options.Window));
        });

        return PartitionedRateLimiter.CreateChained(perUser, perIp);
    }

    /// <summary>Gets the account of the caller, which is the <c>sub</c> claim of its token.</summary>
    /// <param name="context">The HTTP context.</param>
    /// <returns>The subject, or <see langword="null"/> when the caller is not signed in.</returns>
    public static string? GetUserId(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var subject = context.User.FindFirst(SecurityClaimTypes.Subject)?.Value;

        return string.IsNullOrWhiteSpace(subject) ? null : subject;
    }

    private static bool IsExempt(HttpContext context) =>
        _exemptPaths.Any(path => context.Request.Path.StartsWithSegments(path, StringComparison.OrdinalIgnoreCase));

    private static string GetIpAddress(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static FixedWindowRateLimiterOptions Window(
        int permitLimit,
        TimeSpan window) =>
        new()
        {
            PermitLimit = permitLimit,
            Window = window,
            QueueLimit = 0,
            AutoReplenishment = true,
        };
}
