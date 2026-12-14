namespace Rotamo.Backoffice.Formatting;

/// <summary>One line of the details of a document, ready to show.</summary>
/// <param name="Label">What the value is.</param>
/// <param name="Value">The value, formatted.</param>
/// <param name="IsWarning">Whether the value needs attention, such as an expired licence.</param>
public sealed record DocumentField(
    string Label,
    string Value,
    bool IsWarning);
