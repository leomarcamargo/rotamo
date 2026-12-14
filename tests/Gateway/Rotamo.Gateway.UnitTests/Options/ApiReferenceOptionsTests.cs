using System.ComponentModel.DataAnnotations;
using Rotamo.Gateway.API.Options;
using Shouldly;

namespace Rotamo.Gateway.UnitTests.Options;

public sealed class ApiReferenceOptionsTests
{
    [Fact]
    public void Validate_WhenTheReferenceIsDisabled_ShouldNotRequireTheUrls()
    {
        var options = new ApiReferenceOptions { Enabled = false };

        Validate(options).ShouldBeEmpty();
    }

    [Fact]
    public void Validate_WhenTheReferenceIsEnabledWithoutTheKeycloakUrls_ShouldFailForEachOne()
    {
        var options = new ApiReferenceOptions { Enabled = true };

        var members = Validate(options).SelectMany(result => result.MemberNames).ToList();

        members.ShouldBe([nameof(ApiReferenceOptions.AuthorizationUrl), nameof(ApiReferenceOptions.TokenUrl)], ignoreOrder: true);
    }

    [Fact]
    public void Validate_WhenTheReferenceIsEnabledAndConfigured_ShouldPass()
    {
        var options = new ApiReferenceOptions
        {
            Enabled = true,
            AuthorizationUrl = "http://localhost:18080/realms/rotamo/protocol/openid-connect/auth",
            TokenUrl = "http://localhost:18080/realms/rotamo/protocol/openid-connect/token",
        };

        Validate(options).ShouldBeEmpty();
    }

    private static List<ValidationResult> Validate(ApiReferenceOptions options) =>
        [.. options.Validate(new ValidationContext(options))];
}
