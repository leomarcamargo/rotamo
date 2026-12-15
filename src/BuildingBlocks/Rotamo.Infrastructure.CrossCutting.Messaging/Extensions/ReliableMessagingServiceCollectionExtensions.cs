using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Rotamo.Application.Core.Messaging.Abstractions;
using Rotamo.Infrastructure.CrossCutting.Messaging.DeadLetters;
using Rotamo.Infrastructure.CrossCutting.Messaging.Inbox;
using Rotamo.Infrastructure.CrossCutting.Messaging.Options;
using Rotamo.Infrastructure.CrossCutting.Messaging.Outbox;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Consuming.Abstractions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing.Abstractions;

namespace Rotamo.Infrastructure.CrossCutting.Messaging.Extensions;

/// <summary>Registration of the outbox, the inbox and the dead-letter writer.</summary>
public static class ReliableMessagingServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IOutbox"/>, <see cref="IInbox"/>, the <see cref="IDeadLetterWriter"/> and the hosted service
    /// that publishes the outbox, all over the context of the service. Call <c>AddRabbitMqMessaging</c> first and
    /// <c>ApplyMessaging</c> in the model.
    /// </summary>
    /// <typeparam name="TContext">The database context of the service.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Changes the publisher settings.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddReliableMessaging<TContext>(
        this IServiceCollection services,
        Action<OutboxOptions>? configure = null)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(TimeProvider.System);
        services.AddOptions<OutboxOptions>();

        if (configure is not null)
            services.Configure(configure);

        services.AddScoped<IOutbox>(serviceProvider => new OutboxWriter(
            serviceProvider.GetRequiredService<TContext>(),
            serviceProvider.GetRequiredService<IOutgoingMessageFactory>(),
            serviceProvider.GetRequiredService<TimeProvider>()));
        services.AddScoped<IInbox>(serviceProvider => new InboxService(
            serviceProvider.GetRequiredService<TContext>(),
            serviceProvider.GetRequiredService<TimeProvider>()));
        services.AddScoped<IDeadLetterWriter>(serviceProvider => new DeadLetterWriter(
            serviceProvider.GetRequiredService<TContext>(),
            serviceProvider.GetRequiredService<TimeProvider>()));
        services.AddHostedService<OutboxPublisher<TContext>>();

        return services;
    }
}
