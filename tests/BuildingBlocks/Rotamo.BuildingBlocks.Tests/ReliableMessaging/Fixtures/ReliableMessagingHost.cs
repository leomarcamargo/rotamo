using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rotamo.BuildingBlocks.Tests.Messaging.Fixtures;
using Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fakes;
using Rotamo.Contracts.Topologies;
using Rotamo.Infrastructure.CrossCutting.Messaging.Extensions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Extensions;

namespace Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fixtures;

/// <summary>
/// A service as it is wired in production: RabbitMQ, the context of the service, the outbox publisher and a consumer
/// with an inbox. It runs until it is disposed.
/// </summary>
internal sealed class ReliableMessagingHost : IAsyncDisposable
{
    private readonly ServiceProvider _serviceProvider;

    private ReliableMessagingHost(ServiceProvider serviceProvider) => _serviceProvider = serviceProvider;

    /// <summary>Gets the services of the host.</summary>
    public IServiceProvider Services => _serviceProvider;

    /// <summary>Builds the host and starts its hosted services.</summary>
    /// <param name="messagingFixture">The RabbitMQ container.</param>
    /// <param name="connectionString">The database of the service.</param>
    /// <param name="handlerCounter">Counts the handled messages.</param>
    /// <param name="cancellationToken">Cancels the start.</param>
    /// <returns>The running host.</returns>
    public static async Task<ReliableMessagingHost> StartAsync(
        MessagingFixture messagingFixture,
        string connectionString,
        HandlerCounter handlerCounter,
        CancellationToken cancellationToken)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(messagingFixture.Connection);
        services.AddSingleton(handlerCounter);
        services.AddRabbitMqMessaging(options => options.Source = "tests");
        services.AddDbContext<ReliableMessagingDbContext>(options => options.UseSqlServer(connectionString));
        services.AddReliableMessaging<ReliableMessagingDbContext>(options => options.PollingInterval = TimeSpan.FromMilliseconds(100));
        services.AddRabbitMqConsumer<EffectHandler>(QueueNames.FleetRidesEvents);

        var serviceProvider = services.BuildServiceProvider();

        foreach (var hostedService in serviceProvider.GetServices<IHostedService>())
            await hostedService.StartAsync(cancellationToken);

        return new ReliableMessagingHost(serviceProvider);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var hostedService in _serviceProvider.GetServices<IHostedService>())
            await hostedService.StopAsync(CancellationToken.None);

        await _serviceProvider.DisposeAsync();
    }
}
