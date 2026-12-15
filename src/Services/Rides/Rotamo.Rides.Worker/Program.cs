using Rotamo.Contracts.Topologies;
using Rotamo.Infrastructure.CrossCutting.Messaging.Extensions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Extensions;
using Rotamo.Rides.Application.Extensions;
using Rotamo.Rides.Application.Options;
using Rotamo.Rides.Infrastructure.Data.Contexts;
using Rotamo.Rides.Infrastructure.Data.Extensions;
using Rotamo.Rides.Worker.Consumers;
using Rotamo.Rides.Worker.Jobs;
using Rotamo.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddRidesData();
builder.Services.AddRidesEventHandling();

// The events of the worker are saved with the change in the outbox and published to RabbitMQ in the background.
builder.AddRabbitMqMessaging("rabbitmq");
builder.Services.AddReliableMessaging<RidesDbContext>();

// The events of Fleet arrive in order, one at a time: the queue has a single active consumer (ADR 0028).
builder.Services.AddRabbitMqConsumer<FleetEventsHandler>(
    QueueNames.RidesFleetEvents,
    options => options.ConcurrentMessages = 1);

builder.Services.AddOptions<PendingRideOptions>()
    .BindConfiguration(PendingRideOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddHostedService<PendingRideTimeoutJob>();

var app = builder.Build();

// The host only serves the health checks of the service defaults.
app.MapDefaultEndpoints();

await app.RunAsync();
