using System.ComponentModel.DataAnnotations;
using Rotamo.Gateway.API.Options;
using Shouldly;

namespace Rotamo.Gateway.UnitTests.Options;

public sealed class RateLimitingOptionsTests
{
    [Fact]
    public void Validate_WhenTheDefaultsAreUsed_ShouldPass() =>
        Validate(new RateLimitingOptions()).ShouldBeEmpty();

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("-00:00:10")]
    [InlineData("2.00:00:00")]
    public void Validate_WhenTheWindowIsOutOfRange_ShouldFail(string window)
    {
        var options = new RateLimitingOptions { Window = TimeSpan.Parse(window, System.Globalization.CultureInfo.InvariantCulture) };

        Validate(options).ShouldNotBeEmpty();
    }

    [Theory]
    [InlineData(0, 300)]
    [InlineData(120, 0)]
    public void Validate_WhenAPermitLimitIsNotPositive_ShouldFail(
        int userPermitLimit,
        int ipPermitLimit)
    {
        var options = new RateLimitingOptions { UserPermitLimit = userPermitLimit, IpPermitLimit = ipPermitLimit };

        Validate(options).ShouldNotBeEmpty();
    }

    private static List<ValidationResult> Validate(RateLimitingOptions options)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(options, new ValidationContext(options), results, validateAllProperties: true);

        return results;
    }
}
