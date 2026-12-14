using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Rotamo.Infrastructure.CrossCutting.Security.Abstractions;
using Rotamo.Infrastructure.CrossCutting.Security.Configurations;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Handlers;
using Rotamo.Infrastructure.CrossCutting.Security.Options;
using Rotamo.Infrastructure.CrossCutting.Security.Requirements;
using Rotamo.Infrastructure.CrossCutting.Security.Services;

namespace Rotamo.Infrastructure.CrossCutting.Security.Extensions;

/// <summary>Registers authentication, authorization and the token handler of a service.</summary>
public static class SecurityServiceCollectionExtensions
{
    /// <summary>
    /// Validates JWT bearer tokens for the API. Reads <c>Authentication:MetadataAddress</c>, <c>ValidIssuer</c> and
    /// <c>Audience</c>, and fails the start when one is missing.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddRotamoAuthentication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<JwtAuthenticationOptions>()
            .BindConfiguration(JwtAuthenticationOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IConfigureOptions<JwtBearerOptions>, ConfigureJwtBearerOptions>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        return services;
    }

    /// <summary>
    /// Registers the authorization handlers and the policies every API shares (<see cref="SecurityPolicies"/>). Scope
    /// policies of the API are added in <paramref name="configure"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Adds the policies of the API, for example with <c>AddScopePolicy</c>.</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddRotamoAuthorization(
        this IServiceCollection services,
        Action<AuthorizationOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IAuthorizationHandler, ScopeAuthorizationHandler>();
        services.AddSingleton<IAuthorizationHandler, ResourceOwnerAuthorizationHandler>();

        services.AddAuthorizationBuilder()
            .AddPolicy(SecurityPolicies.Account, policy => policy.RequireAuthenticatedUser().RequireRole(Roles.Account))
            .AddPolicy(
                SecurityPolicies.Operator,
                policy => policy.RequireAuthenticatedUser().RequireRole(Roles.FleetOperator, Roles.Admin))
            .AddPolicy(
                SecurityPolicies.ResourceOwner,
                policy => policy.RequireAuthenticatedUser().AddRequirements(new ResourceOwnerRequirement()));

        if (configure is not null)
            services.Configure(configure);

        return services;
    }

    /// <summary>
    /// Registers the client credentials flow: the settings from <c>Keycloak</c>, the token provider with its cache and the
    /// client that calls the token endpoint.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddClientCredentials(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<ClientCredentialsOptions>()
            .BindConfiguration(ClientCredentialsOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddHttpClient(ClientCredentialsTokenProvider.HttpClientName);
        services.TryAddSingleton<IClientCredentialsTokenProvider, ClientCredentialsTokenProvider>();
        services.TryAddTransient<ClientCredentialsHandler>();

        return services;
    }

    /// <summary>Sends the requests of this client with the access token of the service. Call <c>AddClientCredentials</c> once.</summary>
    /// <param name="builder">The HTTP client builder.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IHttpClientBuilder AddClientCredentialsHandler(this IHttpClientBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.AddHttpMessageHandler<ClientCredentialsHandler>();
    }
}
