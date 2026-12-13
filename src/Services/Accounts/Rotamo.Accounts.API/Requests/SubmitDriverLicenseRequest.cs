namespace Rotamo.Accounts.API.Requests;

/// <summary>
/// The form of the request that submits a driver licence. It is multipart because the scan is optional. It is a class
/// with init properties because the form binder of minimal APIs does not leave a constructor parameter of a record
/// optional.
/// </summary>
public sealed class SubmitDriverLicenseRequest
{
    /// <summary>Gets the licence number, 11 digits.</summary>
    public string Number { get; init; } = string.Empty;

    /// <summary>Gets the licence category.</summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>Gets the last day the licence is valid.</summary>
    public DateOnly ExpiresOn { get; init; }

    /// <summary>Gets the scan of the licence (JPEG, PNG, WebP or PDF), when the person sends one.</summary>
    public IFormFile? Scan { get; init; }
}
