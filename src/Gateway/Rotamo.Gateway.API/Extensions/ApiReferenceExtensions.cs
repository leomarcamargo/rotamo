using Microsoft.Extensions.Options;
using Rotamo.Gateway.API.Endpoints;
using Rotamo.Gateway.API.Options;
using Scalar.AspNetCore;

namespace Rotamo.Gateway.API.Extensions;

/// <summary>Registers and maps the API reference (Scalar) with the documents of the services and the sign-in with Keycloak.</summary>
public static class ApiReferenceExtensions
{
    private const string SecurityScheme = "OAuth2";

    /// <summary>Registers the settings and the client that reads the documents of the services.</summary>
    /// <param name="builder">The application builder.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static WebApplicationBuilder AddApiReference(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddOptions<Options.ApiReferenceOptions>()
            .BindConfiguration(Options.ApiReferenceOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        builder.Services.AddHttpClient(OpenApiDocumentEndpoints.HttpClientName);

        return builder;
    }

    /// <summary>
    /// Maps <c>/scalar</c> and the documents when <c>Scalar:Enabled</c> is true. The page signs the user in with the
    /// public client <c>rotamo-scalar</c> (authorization code with PKCE) and calls the APIs through the gateway.
    /// </summary>
    /// <param name="app">The web application.</param>
    /// <returns>The same application, for chaining.</returns>
    public static WebApplication MapApiReference(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var settings = app.Services.GetRequiredService<IOptions<Options.ApiReferenceOptions>>().Value;

        if (!settings.Enabled)
            return app;

        app.MapOpenApiDocumentEndpoints();

        app.MapScalarApiReference("/scalar", options =>
        {
            foreach (var name in settings.Documents.Keys)
            {
                var title = char.ToUpperInvariant(name[0]) + name[1..];
                var documentPath = OpenApiDocumentEndpoints.RoutePattern.Replace("{name}", name, StringComparison.Ordinal);

                options.AddDocument(name, title, documentPath);
            }

            options.WithTitle("Rotamo API")
                .AddPreferredSecuritySchemes(SecurityScheme)
                .AddAuthorizationCodeFlow(SecurityScheme, flow => flow
                    .WithAuthorizationUrl(settings.AuthorizationUrl)
                    .WithTokenUrl(settings.TokenUrl)
                    .WithPkce(Pkce.Sha256)
                    .WithRedirectUri($"{settings.PublicUrl.TrimEnd('/')}/scalar/")
                    .WithClientId(settings.ClientId));
        });

        return app;
    }
}
