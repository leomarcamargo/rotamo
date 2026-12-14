using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Rotamo.Gateway.API.Constants;
using Rotamo.Gateway.API.Middlewares;
using Rotamo.Gateway.API.Options;
using Rotamo.Gateway.API.RateLimiting;
using Rotamo.Infrastructure.Core.Correlations;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;

namespace Rotamo.Gateway.API.Extensions;

/// <summary>Registers and applies the policies of the edge: authentication, rate limit, request size, CORS and correlation id.</summary>
public static class EdgePolicyExtensions
{
    /// <summary>Registers the settings and the services the edge policies need.</summary>
    /// <param name="builder">The application builder.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static WebApplicationBuilder AddEdgePolicies(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var services = builder.Services;

        services.AddSingleton<ICorrelationContext, CorrelationContext>();

        services.AddOptions<RateLimitingOptions>()
            .BindConfiguration(RateLimitingOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<RequestLimitsOptions>()
            .BindConfiguration(RequestLimitsOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<EdgeCorsOptions>().BindConfiguration(EdgeCorsOptions.SectionName);

        // The gateway checks that the token is valid and issued for one of the APIs it publishes. Each API checks its own
        // audience, its scope and the owner again.
        services.AddRotamoAuthentication();
        services.AddRotamoAuthorization(options =>
            options.AddPolicy(GatewayPolicies.Authenticated, policy => policy.RequireAuthenticatedUser()));

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = (context, _) =>
            {
                // A fixed window does not report the time left, so the client is told to wait for a whole window.
                var window = context.HttpContext.RequestServices.GetRequiredService<IOptions<RateLimitingOptions>>().Value.Window;
                context.HttpContext.Response.Headers.RetryAfter = ((int)window.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
                return ValueTask.CompletedTask;
            };
        });

        // The global limiter needs the settings, which exist only once the services are built.
        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitingOptions>>((limiter, settings) =>
                limiter.GlobalLimiter = EdgeRateLimiting.CreateLimiter(settings.Value));

        services.AddCors();
        services.AddOptions<Microsoft.AspNetCore.Cors.Infrastructure.CorsOptions>()
            .Configure<IOptions<EdgeCorsOptions>>((cors, settings) =>
                cors.AddPolicy(GatewayPolicies.Cors, policy => policy
                    .WithOrigins(settings.Value.AllowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .WithExposedHeaders(GatewayHeaders.CorrelationId, "Retry-After", "Location")));

        return builder;
    }

    /// <summary>
    /// Adds the middlewares of the edge in their order: correlation id, CORS, authentication, rate limit, authorization
    /// and request size.
    /// </summary>
    /// <param name="app">The web application.</param>
    /// <returns>The same application, for chaining.</returns>
    public static WebApplication UseEdgePolicies(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseCors(GatewayPolicies.Cors);
        app.UseAuthentication();

        // After authentication, so a signed-in caller is limited by its account as well as by its address.
        app.UseRateLimiter();
        app.UseAuthorization();
        app.UseMiddleware<RequestSizeLimitMiddleware>();

        return app;
    }
}
