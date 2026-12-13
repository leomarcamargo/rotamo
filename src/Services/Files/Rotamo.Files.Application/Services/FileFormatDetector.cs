using Rotamo.Files.Application.Models;

namespace Rotamo.Files.Application.Services;

/// <summary>
/// Recognizes JPEG, PNG, WebP and PDF by their first bytes. The extension and the media type that the client sends say
/// nothing about the content, so they are never used.
/// </summary>
public static class FileFormatDetector
{
    /// <summary>How many bytes <see cref="Detect"/> needs to tell the formats apart.</summary>
    public const int HeaderLength = 12;

    private static readonly FileFormat _jpeg = new("jpeg", "jpg", "image/jpeg");
    private static readonly FileFormat _png = new("png", "png", "image/png");
    private static readonly FileFormat _webp = new("webp", "webp", "image/webp");
    private static readonly FileFormat _pdf = new("pdf", "pdf", "application/pdf");

    private static readonly byte[] _jpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] _pngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] _riffSignature = "RIFF"u8.ToArray();
    private static readonly byte[] _webpSignature = "WEBP"u8.ToArray();
    private static readonly byte[] _pdfSignature = "%PDF-"u8.ToArray();

    /// <summary>Detects the format of a file from its first bytes.</summary>
    /// <param name="header">The first bytes of the file, at least <see cref="HeaderLength"/> when it has that many.</param>
    /// <returns>The format, or <see langword="null"/> when it is not a supported one.</returns>
    public static FileFormat? Detect(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith(_jpegSignature))
            return _jpeg;

        if (header.StartsWith(_pngSignature))
            return _png;

        if (header.StartsWith(_pdfSignature))
            return _pdf;

        var isWebp = header.Length >= HeaderLength &&
            header[..4].SequenceEqual(_riffSignature) &&
            header.Slice(8, 4).SequenceEqual(_webpSignature);

        return isWebp ? _webp : null;
    }

    /// <summary>Finds a format by the name used in the folder policies.</summary>
    /// <param name="name">The format name, in any letter case.</param>
    /// <returns>The format, or <see langword="null"/> when the name is unknown.</returns>
    public static FileFormat? FindByName(string name) =>
        new[] { _jpeg, _png, _webp, _pdf }.FirstOrDefault(format => string.Equals(format.Name, name, StringComparison.OrdinalIgnoreCase));
}
