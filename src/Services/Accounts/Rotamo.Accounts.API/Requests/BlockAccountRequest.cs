namespace Rotamo.Accounts.API.Requests;

/// <summary>The body of the request to block an account.</summary>
/// <param name="Reason">Why the account is blocked.</param>
public sealed record BlockAccountRequest(string Reason);
