using Rotamo.Files.API.Endpoints;
using Rotamo.Files.API.Jobs;
using Rotamo.Files.Application.Extensions;
using Rotamo.Files.Infrastructure.Data.Extensions;
using Rotamo.Infrastructure.Api.Extensions;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;
using Rotamo.Infrastructure.CrossCutting.StorageAccount.Extensions;
using Rotamo.Infrastructure.CrossCutting.Vault.Extensions;
using Rotamo.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

// Reads secret/rotamo/files/keycloak with the AppRole of this service when Vault:Enabled is true. Another secret
// of the service needs its path added to Vault:Paths in the AppHost.
builder.Configuration.AddVault();
builder.AddServiceDefaults();
builder.AddFilesData();

// The "blobs" connection comes from the AppHost (Azurite locally). Each folder is a container of the Blob service.
builder.AddAzureBlobServiceClient("blobs");
builder.Services.AddAzureBlobStorageProvider();
builder.Services.AddFilesApplication();
builder.Services.AddApiDefaults();
builder.Services.AddRotamoAuthentication();

// Only services call Files, each with the scope of what it does. Which folders a service may use is a setting of the
// folder, so the scope policies accept any client that holds the scope.
builder.Services.AddRotamoAuthorization(options =>
{
    options.AddScopePolicy(Scopes.FilesWrite);
    options.AddScopePolicy(Scopes.FilesRead);
    options.AddScopePolicy(Scopes.FilesDelete);
});
builder.Services.AddOpenApi();
builder.Services.AddHostedService<FileCleanupJob>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapDefaultEndpoints();
app.MapFileEndpoints();

await app.RunAsync();
