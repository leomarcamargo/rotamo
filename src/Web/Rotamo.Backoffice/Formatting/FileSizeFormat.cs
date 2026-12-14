using System.Globalization;

namespace Rotamo.Backoffice.Formatting;

/// <summary>Formats a size in bytes with the largest unit that keeps it above one, such as <c>512 B</c> and <c>1.5 MB</c>.</summary>
public static class FileSizeFormat
{
    private static readonly string[] _units = ["B", "KB", "MB", "GB"];

    /// <summary>Formats a size.</summary>
    /// <param name="bytes">The size in bytes.</param>
    /// <returns>The text.</returns>
    public static string Format(long bytes)
    {
        double size = bytes;
        var unit = 0;

        while (size >= 1024 && unit < _units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        var format = unit == 0 ? "0" : "0.##";
        var text = size.ToString(format, CultureInfo.InvariantCulture);

        return $"{text} {_units[unit]}";
    }
}
