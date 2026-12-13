namespace Rotamo.Accounts.Domain.ValueObjects;

/// <summary>The driver licence of an account. The check is simulated: no real registry is called.</summary>
/// <param name="Number">The licence number, 11 digits.</param>
/// <param name="Category">The licence category, such as <c>B</c> or <c>AB</c>.</param>
/// <param name="ExpiresOn">The last day the licence is valid.</param>
/// <param name="VerifiedAt">When the simulated check accepted the licence.</param>
public sealed record DriverLicense(
    string Number,
    string Category,
    DateOnly ExpiresOn,
    DateTimeOffset VerifiedAt);
