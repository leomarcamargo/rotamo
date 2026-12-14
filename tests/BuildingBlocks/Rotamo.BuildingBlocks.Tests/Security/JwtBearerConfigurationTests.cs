using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Rotamo.BuildingBlocks.Tests.Fakes;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.Security;

public sealed class JwtBearerConfigurationTests
{
    [Theory]
    [InlineData("Production", null, true)]
    [InlineData("Production", "true", true)]
    [InlineData("Production", "false", false)]
    [InlineData("Development", null, false)]
    [InlineData("Development", "true", false)]
    public void RequireHttpsMetadata_ShouldFollowTheSettingAndTheEnvironment(
        string environment,
        string? setting,
        bool expected)
    {
        // Production with HTTPS required would refuse the plain HTTP address of Compose, so the test uses an HTTPS one.
        var options = Resolve(environment, setting, "https://keycloak.test/realms/rotamo/.well-known/openid-configuration");

        options.RequireHttpsMetadata.ShouldBe(expected);
    }

    [Fact]
    public void Configure_WhenProductionRequiresHttpsAndTheAddressIsHttp_ShouldRefuseTheMetadataAddress()
    {
        // The failure that the setting avoids: Compose runs the services as Production against a plain HTTP Keycloak.
        Should.Throw<InvalidOperationException>(() => Resolve("Production", null, "http://keycloak:8080/realms/rotamo/.well-known/openid-configuration"));
    }

    [Fact]
    public void Configure_ShouldUseTheInternalMetadataThePublicIssuerAndTheAudience()
    {
        var options = Resolve("Production", "false", "http://keycloak:8080/realms/rotamo/.well-known/openid-configuration");

        options.MetadataAddress.ShouldBe("http://keycloak:8080/realms/rotamo/.well-known/openid-configuration");
        options.TokenValidationParameters.ValidIssuer.ShouldBe("http://localhost:18080/realms/rotamo");
        options.TokenValidationParameters.ValidAudiences.ShouldBe(["rotamo-fleet-api"]);
        options.MapInboundClaims.ShouldBeFalse();
    }

    [Fact]
    public void Configure_WhenSeveralAudiencesAreSet_ShouldAcceptAllOfThem()
    {
        var extra = new Dictionary<string, string?>
        {
            ["Authentication:Audience"] = null,
            ["Authentication:Audiences:0"] = "rotamo-rides-api",
            ["Authentication:Audiences:1"] = "rotamo-fleet-api",
        };

        var options = Resolve("Production", "false", "http://keycloak:8080/realms/rotamo/.well-known/openid-configuration", extra);

        options.TokenValidationParameters.ValidAudiences.ShouldBe(["rotamo-rides-api", "rotamo-fleet-api"]);
    }

    [Fact]
    public void Configure_WhenNoAudienceIsSet_ShouldRefuseToStart()
    {
        var extra = new Dictionary<string, string?> { ["Authentication:Audience"] = null };

        Should.Throw<OptionsValidationException>(() => Resolve(
            "Production",
            "false",
            "http://keycloak:8080/realms/rotamo/.well-known/openid-configuration",
            extra));
    }

    private static JwtBearerOptions Resolve(
        string environment,
        string? requireHttpsMetadata,
        string metadataAddress,
        Dictionary<string, string?>? extra = null)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Authentication:MetadataAddress"] = metadataAddress,
            ["Authentication:ValidIssuer"] = "http://localhost:18080/realms/rotamo",
            ["Authentication:Audience"] = "rotamo-fleet-api",
        };

        if (requireHttpsMetadata is not null)
            settings["Authentication:RequireHttpsMetadata"] = requireHttpsMetadata;

        foreach (var (key, value) in extra ?? [])
        {
            settings[key] = value;
        }

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
        services.AddSingleton<IHostEnvironment>(new FakeHostEnvironment(environment));
        services.AddRotamoAuthentication();

        return services.BuildServiceProvider()
            .GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);
    }
}
