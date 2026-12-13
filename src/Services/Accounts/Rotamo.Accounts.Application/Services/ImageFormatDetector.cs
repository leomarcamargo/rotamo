using Rotamo.Accounts.Application.Models;

namespace Rotamo.Accounts.Application.Services;

/// <summary>
/// Recognizes JPEG, PNG and WebP by their first bytes. The extension and the media type that the client sends say
/// nothing about the content, so they are never used.
/// </summary>
public static class ImageFormatDetector
{
    /// <summary>How many bytes <see cref="Detect"/> needs to tell the formats apart.</summary>
    public const int HeaderLength = 12;

    private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] _riff = "RIFF"u8.ToArray();
    private static readonly byte[] _webp = "WEBP"u8.ToArray();

    /// <summary>Detects the format of an image from its first bytes.</summary>
    /// <param name="header">The first bytes of the file, at least <see cref="HeaderLength"/> when it has that many.</param>
    /// <returns>The format, or <see langword="null"/> when it is not a supported image.</returns>
    public static ImageFormat? Detect(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith(_jpeg))
            return new ImageFormat("jpg", "image/jpeg");

        if (header.StartsWith(_png))
            return new ImageFormat("png", "image/png");

        var isWebp = header.Length >= HeaderLength &&
            header[..4].SequenceEqual(_riff) &&
            header.Slice(8, 4).SequenceEqual(_webp);

        return isWebp ? new ImageFormat("webp", "image/webp") : null;
    }
}
