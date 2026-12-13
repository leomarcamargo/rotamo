using Rotamo.Files.Application.Services;
using Rotamo.Files.TestSupport.Samples;
using Shouldly;

namespace Rotamo.Files.UnitTests.Services;

public sealed class FileFormatDetectorTests
{
    [Fact]
    public void Detect_WhenTheFileIsAJpeg_ShouldReturnJpeg() =>
        FileFormatDetector.Detect(SampleFiles.Jpeg())!.ContentType.ShouldBe("image/jpeg");

    [Fact]
    public void Detect_WhenTheFileIsAPng_ShouldReturnPng() =>
        FileFormatDetector.Detect(SampleFiles.Png())!.ContentType.ShouldBe("image/png");

    [Fact]
    public void Detect_WhenTheFileIsAWebp_ShouldReturnWebp() =>
        FileFormatDetector.Detect(SampleFiles.Webp())!.Extension.ShouldBe("webp");

    [Fact]
    public void Detect_WhenTheFileIsAPdf_ShouldReturnPdf() =>
        FileFormatDetector.Detect(SampleFiles.Pdf())!.ContentType.ShouldBe("application/pdf");

    [Fact]
    public void Detect_WhenTheFileIsAGif_ShouldReturnNull() =>
        FileFormatDetector.Detect(SampleFiles.Gif()).ShouldBeNull();

    [Fact]
    public void Detect_WhenTheFileIsAnExecutable_ShouldReturnNull() =>
        FileFormatDetector.Detect(SampleFiles.Executable()).ShouldBeNull();

    [Fact]
    public void Detect_WhenTheFileIsEmpty_ShouldReturnNull() =>
        FileFormatDetector.Detect([]).ShouldBeNull();

    [Fact]
    public void Detect_WhenARiffFileIsNotWebp_ShouldReturnNull()
    {
        byte[] wave = [.. "RIFF"u8, 0, 0, 0, 0, .. "WAVE"u8];

        FileFormatDetector.Detect(wave).ShouldBeNull();
    }

    [Theory]
    [InlineData("jpeg")]
    [InlineData("PNG")]
    [InlineData("webp")]
    [InlineData("pdf")]
    public void FindByName_WhenTheNameIsKnown_ShouldReturnTheFormat(string name) =>
        FileFormatDetector.FindByName(name).ShouldNotBeNull();

    [Fact]
    public void FindByName_WhenTheNameIsUnknown_ShouldReturnNull() =>
        FileFormatDetector.FindByName("gif").ShouldBeNull();
}
