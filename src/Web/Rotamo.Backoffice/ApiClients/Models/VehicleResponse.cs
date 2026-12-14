using System.Text.Json.Serialization;
using Rotamo.Backoffice.ApiClients.Converters;

namespace Rotamo.Backoffice.ApiClients.Models;

/// <summary>A vehicle as the Fleet API returns it.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="Plate">The license plate.</param>
/// <param name="Model">The model.</param>
/// <param name="Category">The class of the vehicle.</param>
/// <param name="EnergyType">What moves the vehicle.</param>
/// <param name="Status">The current status.</param>
/// <param name="PhotoUrl">A short-lived signed URL of the photo, when there is one.</param>
public sealed record VehicleResponse(
    Guid Id,
    string Plate,
    string Model,
    [property: JsonConverter(typeof(StringOrNumberJsonConverter))] string Category,
    [property: JsonConverter(typeof(StringOrNumberJsonConverter))] string EnergyType,
    [property: JsonConverter(typeof(StringOrNumberJsonConverter))] string Status,
    Uri? PhotoUrl);
