using System.Text.Json.Serialization;
using Rotamo.Backoffice.ApiClients.Converters;

namespace Rotamo.Backoffice.ApiClients.Models;

/// <summary>One entry of the status history of an account.</summary>
/// <param name="Id">The identifier of the entry.</param>
/// <param name="Action">What the operator did.</param>
/// <param name="Reason">Why, when there is a reason.</param>
/// <param name="OperatorId">The operator who did it.</param>
/// <param name="OccurredAt">When it happened.</param>
public sealed record StatusChangeResponse(
    Guid Id,
    [property: JsonConverter(typeof(StringOrNumberJsonConverter))] string Action,
    string? Reason,
    Guid OperatorId,
    DateTimeOffset OccurredAt);
