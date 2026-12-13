using System.ComponentModel.DataAnnotations;
using Rotamo.Accounts.Application.Options;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Options;

public sealed class PhotoOptionsTests
{
    [Fact]
    public void Validate_WhenTheDefaultsAreUsed_ShouldPass() =>
        ErrorsOf(new PhotoOptions()).ShouldBeEmpty();

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("-01:00:00")]
    [InlineData("8.00:00:00")]
    public void Validate_WhenTheGracePeriodIsOutOfRange_ShouldFail(string value) =>
        ErrorsOf(new PhotoOptions { OrphanGracePeriod = TimeSpan.Parse(value, System.Globalization.CultureInfo.InvariantCulture) })
            .ShouldHaveSingleItem().ShouldContain(nameof(PhotoOptions.OrphanGracePeriod));

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("-00:10:00")]
    public void Validate_WhenTheCleanupIntervalIsNotPositive_ShouldFail(string value) =>
        ErrorsOf(new PhotoOptions { CleanupInterval = TimeSpan.Parse(value, System.Globalization.CultureInfo.InvariantCulture) })
            .ShouldHaveSingleItem().ShouldContain(nameof(PhotoOptions.CleanupInterval));

    [Theory]
    [InlineData(0)]
    [InlineData(PhotoOptions.MaximumAllowedBytes + 1)]
    public void Validate_WhenTheSizeLimitIsOutOfRange_ShouldFail(int maxBytes) =>
        ErrorsOf(new PhotoOptions { MaxBytes = maxBytes })
            .ShouldHaveSingleItem().ShouldContain(nameof(PhotoOptions.MaxBytes));

    private static List<string> ErrorsOf(PhotoOptions options)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(options, new ValidationContext(options), results, validateAllProperties: true);
        return [.. results.Select(result => result.ErrorMessage ?? string.Empty)];
    }
}
