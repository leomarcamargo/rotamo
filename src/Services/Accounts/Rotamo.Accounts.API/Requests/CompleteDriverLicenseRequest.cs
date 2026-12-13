namespace Rotamo.Accounts.API.Requests;

/// <summary>The body of the request to complete the driver licence.</summary>
/// <param name="Number">The licence number, 11 digits.</param>
/// <param name="Category">The licence category, such as <c>B</c>.</param>
/// <param name="ExpiresOn">The last day the licence is valid.</param>
public sealed record CompleteDriverLicenseRequest(
    string Number,
    string Category,
    DateOnly ExpiresOn);
