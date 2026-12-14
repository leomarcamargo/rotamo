using Microsoft.Extensions.Options;
using Rotamo.Backoffice.ApiClients.Abstractions;
using Rotamo.Backoffice.ApiClients.Options;
using Rotamo.Backoffice.Authentication.Handlers;
using Rotamo.Backoffice.Handlers;

namespace Rotamo.Backoffice.ApiClients.Extensions;

/// <summary>Registration of the typed clients of the APIs.</summary>
public static class ApiClientServiceCollectionExtensions
{
    /// <summary>
    /// Adds the clients of Fleet and Accounts. The address of each is resolved by service discovery, a call carries a
    /// correlation id and the token of the operator, and the resilience of the service defaults applies (an unsafe method is
    /// never retried).
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddBackofficeApiClients(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<ApiEndpointsOptions>()
            .BindConfiguration(ApiEndpointsOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddTransient<CorrelationIdHandler>();

        services.AddHttpClient<IFleetApiClient, FleetApiClient>(
                (serviceProvider, client) =>
                    client.BaseAddress = new Uri(serviceProvider.GetRequiredService<IOptions<ApiEndpointsOptions>>().Value.Fleet))
            .AddHttpMessageHandler<CorrelationIdHandler>()
            .AddHttpMessageHandler<UserTokenHandler>();

        services.AddHttpClient<IAccountsApiClient, AccountsApiClient>(
                (serviceProvider, client) =>
                    client.BaseAddress = new Uri(serviceProvider.GetRequiredService<IOptions<ApiEndpointsOptions>>().Value.Accounts))
            .AddHttpMessageHandler<CorrelationIdHandler>()
            .AddHttpMessageHandler<UserTokenHandler>();

        return services;
    }
}
