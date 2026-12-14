using Microsoft.AspNetCore.HttpOverrides;
using Rotamo.Gateway.API.Extensions;
using Rotamo.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Aspire turns the forwarded headers on in the generated Compose file and trusts every caller. The gateway keys its IP
// limit on the address of the connection, so a client must not be able to choose it with X-Forwarded-For.
builder.Services.PostConfigure<ForwardedHeadersOptions>(options => options.ForwardedHeaders = ForwardedHeaders.None);
builder.AddEdgePolicies();
builder.AddApiReference();

// The routes and clusters are in appsettings.json. Their destinations are service names (http://accounts) that service
// discovery resolves, so the same file works under Aspire and under Compose.
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver();

var app = builder.Build();

app.UseEdgePolicies();

app.MapDefaultEndpoints();
app.MapApiReference();
app.MapReverseProxy();

await app.RunAsync();

/// <summary>Makes the entry point visible to <c>WebApplicationFactory</c> in the integration tests.</summary>
public partial class Program;
