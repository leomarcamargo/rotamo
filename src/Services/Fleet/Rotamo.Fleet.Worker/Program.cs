using Rotamo.Contracts.Topologies;
using Rotamo.Fleet.Application.Extensions;
using Rotamo.Fleet.Application.Options;
using Rotamo.Fleet.Infrastructure.Data.Contexts;
using Rotamo.Fleet.Infrastructure.Data.Extensions;
using Rotamo.Fleet.Worker.Consumers;
using Rotamo.Infrastructure.CrossCutting.Messaging.Extensions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Extensions;
using Rotamo.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddFleetData();
builder.Services.AddFleetEventHandling();
builder.Services.AddOptions<FakeTelematicsOptions>().BindConfiguration(FakeTelematicsOptions.SectionName);

// The events of the worker are saved with the change in the outbox and published to RabbitMQ in the background.
builder.AddRabbitMqMessaging("rabbitmq");
builder.Services.AddReliableMessaging<FleetDbContext>();

// The events of Rides are handled one at a time, in the order the queue delivers them (ADR 0028).
builder.Services.AddRabbitMqConsumer<RidesEventsHandler>(
    QueueNames.FleetRidesEvents,
    options => options.ConcurrentMessages = 1);

var app = builder.Build();

// The host only serves the health checks of the service defaults.
app.MapDefaultEndpoints();

await app.RunAsync();
