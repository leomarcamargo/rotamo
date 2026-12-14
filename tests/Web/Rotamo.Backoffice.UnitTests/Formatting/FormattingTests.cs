using Rotamo.Backoffice.Formatting;
using Shouldly;

namespace Rotamo.Backoffice.UnitTests.Formatting;

public sealed class FormattingTests
{
    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(512, "512 B")]
    [InlineData(2048, "2 KB")]
    [InlineData(1572864, "1.5 MB")]
    public void FileSizeFormat_ShouldUseTheLargestUnit(
        long bytes,
        string expected)
    {
        FileSizeFormat.Format(bytes).ShouldBe(expected);
    }

    [Fact]
    public void DateTimeFormat_ShouldShowUtc()
    {
        var value = new DateTimeOffset(2026, 12, 14, 7, 30, 0, TimeSpan.FromHours(-3));

        DateTimeFormat.Format(value).ShouldBe("14 Dec 2026 10:30 UTC");
    }
}
