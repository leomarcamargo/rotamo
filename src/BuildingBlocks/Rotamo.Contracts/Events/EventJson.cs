using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rotamo.Contracts.Events;

/// <summary>The JSON format of an event payload, shared by every publisher and consumer.</summary>
public static class EventJson
{
    /// <summary>The serializer options: camel case, enums as text.</summary>
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Writes a payload as UTF-8 JSON.</summary>
    /// <typeparam name="TEvent">The event type.</typeparam>
    /// <param name="payload">The payload.</param>
    /// <returns>The message body.</returns>
    public static byte[] Serialize<TEvent>(TEvent payload)
        where TEvent : IIntegrationEvent =>
        JsonSerializer.SerializeToUtf8Bytes(payload, Options);

    /// <summary>Reads a payload from UTF-8 JSON.</summary>
    /// <typeparam name="TEvent">The event type.</typeparam>
    /// <param name="body">The message body.</param>
    /// <returns>The payload.</returns>
    /// <exception cref="JsonException">The body is not a valid payload.</exception>
    public static TEvent Deserialize<TEvent>(ReadOnlySpan<byte> body)
        where TEvent : IIntegrationEvent =>
        JsonSerializer.Deserialize<TEvent>(body, Options)
            ?? throw new JsonException($"The body of {TEvent.Type} is null.");
}
