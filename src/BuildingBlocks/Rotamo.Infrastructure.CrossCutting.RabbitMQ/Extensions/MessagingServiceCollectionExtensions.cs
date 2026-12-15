using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Trace;
using RabbitMQ.Client;
using Rotamo.Infrastructure.Core.Correlations;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Consuming;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Consuming.Abstractions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Diagnostics;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Options;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing.Abstractions;

namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Extensions;

/// <summary>Registration of the publisher and the consumers.</summary>
public static class MessagingServiceCollectionExtensions
{
    /// <summary>
    /// Registers the RabbitMQ connection of the Aspire client integration and the publisher. The <c>source</c> of the
    /// envelopes is the application name unless <paramref name="configure"/> sets another one.
    /// </summary>
    /// <param name="builder">The host builder.</param>
    /// <param name="connectionName">The name of the RabbitMQ resource in the AppHost.</param>
    /// <param name="configure">Changes the messaging options.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IHostApplicationBuilder AddRabbitMqMessaging(
        this IHostApplicationBuilder builder,
        string connectionName,
        Action<MessagingOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddRabbitMQClient(connectionName);
        builder.Services.ConfigureOpenTelemetryTracerProvider((_, tracing) => tracing.AddSource(MessagingDiagnostics.ActivitySourceName));

        builder.Services.AddRabbitMqMessaging(options =>
        {
            options.Source = builder.Environment.ApplicationName;
            configure?.Invoke(options);
        });

        return builder;
    }

    /// <summary>
    /// Registers the publisher over an <see cref="IConnection"/> that the caller already registered. The service
    /// <c>source</c> is required.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Sets the messaging options.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddRabbitMqMessaging(
        this IServiceCollection services,
        Action<MessagingOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.Configure(configure);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ICorrelationContext, CorrelationContext>();
        services.TryAddSingleton<IConfirmedPublisher, ConfirmedPublisher>();
        services.TryAddSingleton<IEventPublisher, RabbitMqEventPublisher>();
        services.TryAddSingleton<IOutgoingMessageFactory, OutgoingMessageFactory>();

        return services;
    }

    /// <summary>
    /// Starts a consumer of one queue. Register an <see cref="IDeadLetterWriter"/> too, and call
    /// <c>AddRabbitMqMessaging</c> first.
    /// </summary>
    /// <typeparam name="THandler">The handler, registered as scoped.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="queue">The queue to read.</param>
    /// <param name="configure">Changes the prefetch and the concurrency.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddRabbitMqConsumer<THandler>(
        this IServiceCollection services,
        string queue,
        Action<ConsumerOptions>? configure = null)
        where THandler : class, IMessageHandler
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(queue);

        var consumerOptions = new ConsumerOptions { Queue = queue };
        configure?.Invoke(consumerOptions);

        services.AddScoped<THandler>();
        services.AddSingleton<IHostedService>(serviceProvider =>
            ActivatorUtilities.CreateInstance<MessageConsumer<THandler>>(serviceProvider, consumerOptions));

        return services;
    }
}
