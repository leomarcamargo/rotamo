namespace Rotamo.Accounts.TestSupport.Images;

/// <summary>Byte arrays that start like real images, for tests of the photo and document uploads. They are not viewable pictures.</summary>
public static class SampleImages
{
    /// <summary>Creates a file that starts like a JPEG.</summary>
    /// <param name="size">The total size in bytes.</param>
    /// <returns>The bytes.</returns>
    public static byte[] Jpeg(int size = 64) => Pad([0xFF, 0xD8, 0xFF, 0xE0], size);

    /// <summary>Creates a file that starts like a PNG.</summary>
    /// <param name="size">The total size in bytes.</param>
    /// <returns>The bytes.</returns>
    public static byte[] Png(int size = 64) => Pad([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], size);

    /// <summary>Creates a file that starts like a WebP: a RIFF container of type WEBP.</summary>
    /// <param name="size">The total size in bytes.</param>
    /// <returns>The bytes.</returns>
    public static byte[] Webp(int size = 64) =>
        Pad([.. "RIFF"u8, 0x00, 0x00, 0x00, 0x00, .. "WEBP"u8], size);

    /// <summary>Creates a file that starts like a PDF.</summary>
    /// <param name="size">The total size in bytes.</param>
    /// <returns>The bytes.</returns>
    public static byte[] Pdf(int size = 64) => Pad("%PDF-1.7"u8.ToArray(), size);

    /// <summary>Creates a file that starts like a GIF, which is not an accepted format.</summary>
    /// <returns>The bytes.</returns>
    public static byte[] Gif() => Pad("GIF89a"u8.ToArray(), 64);

    /// <summary>Creates a file that starts like a Windows executable, as a renamed program would.</summary>
    /// <returns>The bytes.</returns>
    public static byte[] Executable() => Pad("MZ"u8.ToArray(), 64);

    private static byte[] Pad(
        byte[] header,
        int size)
    {
        var bytes = new byte[Math.Max(size, header.Length)];
        header.CopyTo(bytes, 0);
        return bytes;
    }
}
