using System.Text.Json.Serialization;
using Rotamo.Backoffice.ApiClients.Converters;

namespace Rotamo.Backoffice.ApiClients.Models;

/// <summary>A document of an account, with the number masked.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="Type">The kind of document.</param>
/// <param name="MaskedNumber">The number with all but the last three digits hidden.</param>
/// <param name="Parameters">What only this kind has, such as the category of a driver licence, by key.</param>
/// <param name="HasScan">Whether the person sent a scan.</param>
/// <param name="ScanUrl">A short-lived signed URL of the scan, when there is one.</param>
/// <param name="IsCurrent">Whether this is the document that counts.</param>
/// <param name="SubmittedAt">When the document was submitted.</param>
public sealed record DocumentResponse(
    Guid Id,
    [property: JsonConverter(typeof(StringOrNumberJsonConverter))] string Type,
    string MaskedNumber,
    IReadOnlyDictionary<string, string> Parameters,
    bool HasScan,
    Uri? ScanUrl,
    bool IsCurrent,
    DateTimeOffset SubmittedAt);
