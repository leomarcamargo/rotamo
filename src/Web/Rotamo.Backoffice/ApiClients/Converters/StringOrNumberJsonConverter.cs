using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rotamo.Backoffice.ApiClients.Converters;

/// <summary>
/// Reads an enum that the API names (<c>"Economy"</c>) as text, and also reads one it could not name. The APIs write the
/// name of a value that the enum defines and the number of one it does not, such as a row saved before the enum had that
/// value. The number is kept as text, so one bad row shows up as it is instead of failing the whole page.
/// </summary>
public sealed class StringOrNumberJsonConverter : JsonConverter<string>
{
    /// <inheritdoc />
    public override string Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options) =>
        reader.TokenType switch
        {
            JsonTokenType.String => reader.GetString() ?? string.Empty,
            JsonTokenType.Number => NumberAsText(reader),
            JsonTokenType.Null => string.Empty,
            _ => throw new JsonException($"A text or a number was expected, but the value is {reader.TokenType}."),
        };

    /// <inheritdoc />
    public override void Write(
        Utf8JsonWriter writer,
        string value,
        JsonSerializerOptions options) =>
        writer.WriteStringValue(value);

    private static string NumberAsText(Utf8JsonReader reader) =>
        reader.GetDecimal().ToString(CultureInfo.InvariantCulture);
}
