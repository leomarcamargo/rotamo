namespace Rotamo.Backoffice.Formatting;

/// <summary>What a page shows when a call failed.</summary>
/// <param name="Message">What went wrong, in words an operator understands.</param>
/// <param name="SessionExpired">Whether the operator has to sign in again.</param>
public sealed record PageError(
    string Message,
    bool SessionExpired);
