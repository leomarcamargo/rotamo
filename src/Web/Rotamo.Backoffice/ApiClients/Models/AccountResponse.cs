using System.Text.Json.Serialization;
using Rotamo.Backoffice.ApiClients.Converters;

namespace Rotamo.Backoffice.ApiClients.Models;

/// <summary>An account as the Accounts API returns it to an operator.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="Name">The display name.</param>
/// <param name="Email">The e-mail address.</param>
/// <param name="PhoneNumber">The phone number, when given.</param>
/// <param name="Status">Whether the account may start rides.</param>
/// <param name="PhotoUrl">A short-lived signed URL of the profile photo, when there is one.</param>
/// <param name="CreatedAt">When the account was created.</param>
public sealed record AccountResponse(
    Guid Id,
    string Name,
    string Email,
    string? PhoneNumber,
    [property: JsonConverter(typeof(StringOrNumberJsonConverter))] string Status,
    Uri? PhotoUrl,
    DateTimeOffset CreatedAt);
