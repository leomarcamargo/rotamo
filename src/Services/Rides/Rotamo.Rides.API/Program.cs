using Rotamo.Infrastructure.Api.Extensions;
using Rotamo.Infrastructure.CrossCutting.Messaging.Extensions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Extensions;
using Rotamo.Infrastructure.CrossCutting.Redis.Extensions;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;
using Rotamo.Infrastructure.CrossCutting.Vault.Extensions;
using Rotamo.Rides.API.Endpoints;
using Rotamo.Rides.Application.Clients.Accounts;
using Rotamo.Rides.Application.Clients.Fleet;
using Rotamo.Rides.Application.Extensions;
using Rotamo.Rides.Application.Options;
using Rotamo.Rides.Infrastructure.Data.Contexts;
using Rotamo.Rides.Infrastructure.Data.Extensions;
using Rotamo.ServiceDefaults;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Reads secret/rotamo/rides/keycloak with the AppRole of this service when Vault:Enabled is true. Another secret
// of the service needs its path added to Vault:Paths in the AppHost.
builder.Configuration.AddVault();
builder.AddServiceDefaults();
builder.AddRidesData();

// The events of a ride are saved with it in the outbox and published to RabbitMQ in the background (ADR 0031).
builder.AddRabbitMqMessaging("rabbitmq");
builder.Services.AddReliableMessaging<RidesDbContext>();

// Commands fail at once while Redis is down, instead of waiting in the backlog until the lock times out. A start then
// sees the failure of the lock store and goes on with the database guarantee alone.
builder.AddRedisClient("redis", configureOptions: options => options.BacklogPolicy = BacklogPolicy.FailFast);
builder.Services.AddRedisDistributedLock();
builder.Services.AddRidesApplication();
builder.Services.AddOptions<RideLockOptions>()
    .BindConfiguration(RideLockOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// "fleet" and "accounts" are resolved by service discovery.
// Every call carries the token of the rides client, with the scopes of that call (see FleetClient, AccountsClient).
builder.Services.AddClientCredentials();
builder.Services.AddHttpClient<IFleetClient, FleetClient>(client => client.BaseAddress = new Uri("http://fleet"))
    .AddClientCredentialsHandler();
builder.Services.AddHttpClient<IAccountsClient, AccountsClient>(client => client.BaseAddress = new Uri("http://accounts"))
    .AddClientCredentialsHandler();

builder.Services.AddApiDefaults();
builder.Services.AddRotamoAuthentication();
builder.Services.AddRotamoAuthorization();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();

// The OpenAPI document is read by the gateway for its API reference. Compose runs as Production and sets OpenApi:Enabled.
var publishOpenApi = app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("OpenApi:Enabled");

if (publishOpenApi)
    app.MapOpenApi();

app.MapDefaultEndpoints();
app.MapRideEndpoints();

await app.RunAsync();
