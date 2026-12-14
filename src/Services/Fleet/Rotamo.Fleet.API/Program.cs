using Rotamo.Fleet.API.Endpoints;
using Rotamo.Fleet.API.Jobs;
using Rotamo.Fleet.Application.Extensions;
using Rotamo.Fleet.Application.Options;
using Rotamo.Fleet.Infrastructure.Data.Extensions;
using Rotamo.Infrastructure.Api.Extensions;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;
using Rotamo.Infrastructure.CrossCutting.Vault.Extensions;
using Rotamo.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

// Reads secret/rotamo/fleet/keycloak with the AppRole of this service when Vault:Enabled is true. Another secret
// of the service needs its path added to Vault:Paths in the AppHost.
builder.Configuration.AddVault();
builder.AddServiceDefaults();
builder.AddFleetData();
builder.Services.AddFleetApplication();
builder.Services.AddApiDefaults();
builder.Services.AddRotamoAuthentication();

// Only Rides reserves vehicles, and only with the reservation scope.
builder.Services.AddRotamoAuthorization(options =>
{
    options.AddScopePolicy(Scopes.FleetReservationsWrite, ClientIds.Rides);
    options.AddScopePolicy(Scopes.FleetTelemetryRead);
});
builder.Services.AddOpenApi();
builder.Services.AddOptions<ReservationOptions>()
    .BindConfiguration(ReservationOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddHostedService<ReservationExpiryJob>();

var app = builder.Build();

app.UseExceptionHandler();

// The OpenAPI document is read by the gateway for its API reference. Compose runs as Production and sets OpenApi:Enabled.
var publishOpenApi = app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("OpenApi:Enabled");

if (publishOpenApi)
    app.MapOpenApi();

app.MapDefaultEndpoints();
app.MapVehicleEndpoints();
app.MapReservationEndpoints();

await app.RunAsync();
