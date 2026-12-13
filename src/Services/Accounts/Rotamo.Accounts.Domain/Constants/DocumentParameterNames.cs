namespace Rotamo.Accounts.Domain.Constants;

/// <summary>
/// The keys of the parameters a document may carry. A document is generic: what only some types have (the category of a
/// driver licence, the date a document expires) is kept as parameters, as key and value, not as columns.
/// </summary>
public static class DocumentParameterNames
{
    /// <summary>The category of a driver licence, such as <c>B</c> or <c>AB</c>.</summary>
    public const string DriverLicenseCategory = "DriverLicenseCategory";

    /// <summary>The last day a driver licence is valid, as <c>yyyy-MM-dd</c>.</summary>
    public const string DriverLicenseExpirationDate = "DriverLicenseExpirationDate";
}
