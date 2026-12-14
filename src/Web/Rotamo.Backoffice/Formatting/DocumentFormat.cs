using System.Globalization;
using System.Text;
using Rotamo.Backoffice.ApiClients.Models;

namespace Rotamo.Backoffice.Formatting;

/// <summary>
/// Turns what the Accounts API returns for a document (a type and a bag of parameters named after it) into words and
/// dates an operator reads. A parameter it does not know is still shown, with its name split into words.
/// </summary>
public static class DocumentFormat
{
    private const string DateFormat = "yyyy-MM-dd";

    /// <summary>Gives the name of a type of document.</summary>
    /// <param name="type">The type as the API names it, such as <c>DriverLicense</c>.</param>
    /// <returns>The name, such as <c>Driver licence</c>.</returns>
    public static string TypeName(string type) =>
        type == "DriverLicense" ? "Driver licence" : Humanize(type);

    /// <summary>Lists the parameters of a document as labelled values, in a stable order.</summary>
    /// <param name="document">The document.</param>
    /// <param name="today">Today, to tell whether a date has passed.</param>
    /// <returns>The fields to show, without the number, which the card shows by itself.</returns>
    public static IReadOnlyList<DocumentField> Fields(
        DocumentResponse document,
        DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(document);

        return [.. document.Parameters
            .OrderBy(parameter => parameter.Key, StringComparer.Ordinal)
            .Select(parameter => ToField(document.Type, parameter.Key, parameter.Value, today))];
    }

    private static DocumentField ToField(
        string type,
        string key,
        string value,
        DateOnly today)
    {
        // The keys are prefixed with the type ("DriverLicenseCategory"), which the card already says.
        var name = key.StartsWith(type, StringComparison.Ordinal) ? key[type.Length..] : key;
        var label = name == "ExpirationDate" ? "Valid until" : Humanize(name);

        var isDate = DateOnly.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date);
        if (!isDate)
            return new DocumentField(label, value, IsWarning: false);

        var text = date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        var isExpired = name == "ExpirationDate" && date < today;

        return new DocumentField(label, isExpired ? $"{text} (expired)" : text, isExpired);
    }

    // "ExpirationDate" becomes "Expiration date".
    private static string Humanize(string name)
    {
        if (string.IsNullOrEmpty(name))
            return name;

        var words = new StringBuilder();

        for (var index = 0; index < name.Length; index++)
        {
            var letter = name[index];
            var startsWord = index > 0 && char.IsUpper(letter);

            if (startsWord)
                words.Append(' ');

            words.Append(startsWord ? char.ToLowerInvariant(letter) : letter);
        }

        return words.ToString();
    }
}
