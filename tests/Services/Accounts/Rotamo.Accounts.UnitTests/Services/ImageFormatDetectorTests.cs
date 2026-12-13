using Rotamo.Accounts.Application.Services;
using Rotamo.Accounts.TestSupport.Images;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Services;

public sealed class ImageFormatDetectorTests
{
    [Fact]
    public void Detect_WhenTheFileStartsLikeAJpeg_ShouldReturnJpeg()
    {
        var format = ImageFormatDetector.Detect(SampleImages.Jpeg());

        format.ShouldNotBeNull().Extension.ShouldBe("jpg");
        format.ContentType.ShouldBe("image/jpeg");
    }

    [Fact]
    public void Detect_WhenTheFileStartsLikeAPng_ShouldReturnPng()
    {
        var format = ImageFormatDetector.Detect(SampleImages.Png());

        format.ShouldNotBeNull().Extension.ShouldBe("png");
        format.ContentType.ShouldBe("image/png");
    }

    [Fact]
    public void Detect_WhenTheFileIsARiffWebp_ShouldReturnWebp()
    {
        var format = ImageFormatDetector.Detect(SampleImages.Webp());

        format.ShouldNotBeNull().Extension.ShouldBe("webp");
        format.ContentType.ShouldBe("image/webp");
    }

    [Fact]
    public void Detect_WhenTheFileIsARiffThatIsNotWebp_ShouldReturnNothing()
    {
        // A WAV file is also a RIFF container.
        var wav = new byte[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F', 0, 0, 0, 0, (byte)'W', (byte)'A', (byte)'V', (byte)'E' };

        ImageFormatDetector.Detect(wav).ShouldBeNull();
    }

    [Fact]
    public void Detect_WhenTheFileIsAGif_ShouldReturnNothing() =>
        ImageFormatDetector.Detect(SampleImages.Gif()).ShouldBeNull();

    [Fact]
    public void Detect_WhenTheFileIsAnExecutable_ShouldReturnNothing() =>
        ImageFormatDetector.Detect(SampleImages.Executable()).ShouldBeNull();

    [Fact]
    public void Detect_WhenTheFileIsEmpty_ShouldReturnNothing() =>
        ImageFormatDetector.Detect([]).ShouldBeNull();

    [Fact]
    public void Detect_WhenAWebpHeaderIsCutShort_ShouldReturnNothing() =>
        ImageFormatDetector.Detect(SampleImages.Webp().AsSpan(0, 8)).ShouldBeNull();
}
