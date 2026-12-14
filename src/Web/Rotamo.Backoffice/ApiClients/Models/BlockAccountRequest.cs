namespace Rotamo.Backoffice.ApiClients.Models;

/// <summary>The body of the request that blocks an account.</summary>
/// <param name="Reason">Why the account is blocked.</param>
public sealed record BlockAccountRequest(string Reason);
