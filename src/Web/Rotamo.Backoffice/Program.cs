using Rotamo.Backoffice.ApiClients.Extensions;
using Rotamo.Backoffice.Authentication.Extensions;
using Rotamo.Backoffice.Components;
using Rotamo.Backoffice.Endpoints;
using Rotamo.Backoffice.Services;
using Rotamo.Backoffice.Services.Abstractions;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Vault.Extensions;
using Rotamo.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

// Reads secret/rotamo/backoffice/keycloak with the AppRole of this service when Vault:Enabled is true: the client id
// and the secret of the sign-in.
builder.Configuration.AddVault();
builder.AddServiceDefaults();
builder.Services.AddBackofficeAuthentication();
builder.Services.AddBackofficeApiClients();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapAuthenticationEndpoints();

// Every page needs an operator. The health checks stay outside, for the orchestrator.
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .RequireAuthorization(SecurityPolicies.Operator);
app.MapDefaultEndpoints();

await app.RunAsync();

/// <summary>The entry point, public so the tests can host the application.</summary>
public partial class Program;
