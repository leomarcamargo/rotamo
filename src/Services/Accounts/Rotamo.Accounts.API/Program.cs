using Rotamo.Accounts.API.Endpoints;
using Rotamo.Accounts.API.Jobs;
using Rotamo.Accounts.Application.Extensions;
using Rotamo.Accounts.Infrastructure.Data.Extensions;
using Rotamo.Infrastructure.Api.Extensions;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;
using Rotamo.Infrastructure.CrossCutting.StorageAccount.Extensions;
using Rotamo.Infrastructure.CrossCutting.Vault.Extensions;
using Rotamo.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

// Reads secret/rotamo/accounts/keycloak with the AppRole of this service when Vault:Enabled is true. Another secret
// of the service needs its path added to Vault:Paths in the AppHost.
builder.Configuration.AddVault();
builder.AddServiceDefaults();
builder.AddAccountsData();

// The "blobs" connection comes from the AppHost (Azurite locally). Only the photo container is used.
builder.AddAzureBlobServiceClient("blobs");
builder.Services.AddAzureBlobStorageProvider();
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
builder.Services.AddHostedService<OrphanPhotoCleanupJob>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapDefaultEndpoints();
app.MapMeEndpoints();
app.MapAccountEndpoints();
app.MapAccountServiceEndpoints();

await app.RunAsync();
