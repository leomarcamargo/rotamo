using Rotamo.Accounts.Domain.Enums;

namespace Rotamo.Accounts.Application.Dtos;

/// <summary>A document of an account, with the number masked.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="Type">The kind of document.</param>
/// <param name="MaskedNumber">The number with all but the last three digits hidden.</param>
/// <param name="Parameters">What only this kind has (such as <c>DriverLicenseCategory</c>), by key.</param>
/// <param name="HasScan">Whether the person sent a scan.</param>
/// <param name="ScanUrl">A short-lived signed URL of the scan, when there is one and Files answers.</param>
/// <param name="IsCurrent">Whether this is the document that counts. A renewal leaves the previous one <see langword="false"/>.</param>
/// <param name="SubmittedAt">When the document was submitted.</param>
public sealed record DocumentDto(
    Guid Id,
    DocumentType Type,
    string MaskedNumber,
    IReadOnlyDictionary<string, string> Parameters,
    bool HasScan,
    Uri? ScanUrl,
    bool IsCurrent,
    DateTimeOffset SubmittedAt);
