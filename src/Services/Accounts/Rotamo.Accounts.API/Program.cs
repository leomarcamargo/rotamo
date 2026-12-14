using Rotamo.Accounts.API.Endpoints;
using Rotamo.Accounts.API.Jobs;
using Rotamo.Accounts.Application.Clients.Files;
using Rotamo.Accounts.Application.Extensions;
using Rotamo.Accounts.Infrastructure.Data.Extensions;
using Rotamo.Infrastructure.Api.Extensions;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;
using Rotamo.Infrastructure.CrossCutting.Vault.Extensions;
using Rotamo.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

// Reads secret/rotamo/accounts/keycloak with the AppRole of this service when Vault:Enabled is true. Another secret
// of the service needs its path added to Vault:Paths in the AppHost.
builder.Configuration.AddVault();
builder.AddServiceDefaults();
builder.AddAccountsData();

builder.Services.AddAccountsApplication();
builder.Services.AddApiDefaults();
builder.Services.AddRotamoAuthentication();

// The services that need data of an account call with a scope of their own: Payments reads the payment method,
// Notifications reads the contact and Rides reads the status.
builder.Services.AddRotamoAuthorization(options =>
{
    options.AddScopePolicy(Scopes.AccountsPaymentMethodsRead, ClientIds.Payments);
    options.AddScopePolicy(Scopes.AccountsContactsRead, ClientIds.Notifications);
    options.AddScopePolicy(Scopes.AccountsStatusRead, ClientIds.Rides);
});
builder.Services.AddOpenApi();

// Files keeps the photos and the scans of the documents. Every call carries the token of the accounts client, with the
// scopes of that call (see FilesClient).
builder.Services.AddClientCredentials();
builder.Services.AddHttpClient<IFilesClient, FilesClient>(client => client.BaseAddress = new Uri("http://files"))
    .AddClientCredentialsHandler();

// Retries the deletion of the files that no account points at any more and that Files could not delete at once.
builder.Services.AddHostedService<FileDeletionJob>();

var app = builder.Build();

app.UseExceptionHandler();

// The OpenAPI document is read by the gateway for its API reference. Compose runs as Production and sets OpenApi:Enabled.
var publishOpenApi = app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("OpenApi:Enabled");

if (publishOpenApi)
    app.MapOpenApi();

app.MapDefaultEndpoints();
app.MapMeEndpoints();
app.MapAccountEndpoints();
app.MapAccountServiceEndpoints();

await app.RunAsync();
