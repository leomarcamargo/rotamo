namespace Rotamo.Accounts.API.Requests;

/// <summary>The body of the request to change the profile.</summary>
/// <param name="Name">The display name.</param>
/// <param name="PhoneNumber">The phone number, or <see langword="null"/> to remove it.</param>
public sealed record UpdateProfileRequest(
    string Name,
    string? PhoneNumber);
