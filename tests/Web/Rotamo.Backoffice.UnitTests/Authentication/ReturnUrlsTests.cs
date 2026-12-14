using Rotamo.Backoffice.Authentication.Services;
using Shouldly;

namespace Rotamo.Backoffice.UnitTests.Authentication;

public sealed class ReturnUrlsTests
{
    [Theory]
    [InlineData("/vehicles", "/vehicles")]
    [InlineData("/vehicles?page=2", "/vehicles?page=2")]
    [InlineData("/", "/")]
    [InlineData(null, "/")]
    [InlineData("", "/")]
    [InlineData("   ", "/")]
    [InlineData("https://evil.example", "/")]
    [InlineData("//evil.example", "/")]
    [InlineData("/\\evil.example", "/")]
    [InlineData("vehicles", "/")]
    public void Sanitize_ShouldKeepOnlyPathsOfThisSite(
        string? returnUrl,
        string expected)
    {
        ReturnUrls.Sanitize(returnUrl).ShouldBe(expected);
    }
}
