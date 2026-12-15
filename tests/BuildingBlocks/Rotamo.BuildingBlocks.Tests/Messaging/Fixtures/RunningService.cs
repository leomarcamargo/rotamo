using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing.Abstractions;

namespace Rotamo.BuildingBlocks.Tests.Messaging.Fixtures;

/// <summary>A service provider whose hosted consumers are running.</summary>
public sealed class RunningService(ServiceProvider serviceProvider) : IAsyncDisposable
{
    public IEventPublisher EventPublisher => serviceProvider.GetRequiredService<IEventPublisher>();

    public IOutgoingMessageFactory OutgoingMessageFactory => serviceProvider.GetRequiredService<IOutgoingMessageFactory>();

    public async ValueTask DisposeAsync()
    {
        foreach (var hostedService in serviceProvider.GetServices<IHostedService>())
            await hostedService.StopAsync(CancellationToken.None);

        await serviceProvider.DisposeAsync();
    }
}
