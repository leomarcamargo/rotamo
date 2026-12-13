namespace Rotamo.Accounts.Application.Dtos;

/// <summary>The driver licence of an account, with the number masked.</summary>
/// <param name="MaskedNumber">The number with all but the last three digits hidden.</param>
/// <param name="Category">The licence category.</param>
/// <param name="ExpiresOn">The last day the licence is valid.</param>
/// <param name="VerifiedAt">When the simulated check accepted the licence.</param>
public sealed record DriverLicenseDto(
    string MaskedNumber,
    string Category,
    DateOnly ExpiresOn,
    DateTimeOffset VerifiedAt);
