using System.Globalization;

namespace Rotamo.Backoffice.Formatting;

/// <summary>Formats moments in UTC, so the same moment reads the same for every operator.</summary>
public static class DateTimeFormat
{
    /// <summary>Formats a moment such as <c>14 Dec 2026 09:30 UTC</c>.</summary>
    /// <param name="value">The moment.</param>
    /// <returns>The text.</returns>
    public static string Format(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("dd MMM yyyy HH:mm 'UTC'", CultureInfo.InvariantCulture);
}
