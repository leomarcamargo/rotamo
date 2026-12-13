using System.Globalization;
using Rotamo.Accounts.Domain.Constants;
using Rotamo.Accounts.Domain.Enums;
using Rotamo.Domain.Core.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Domain.Entities;

/// <summary>
/// A document of an account. It is generic: the type, the number and the file of the scan are common to every kind, and
/// what only some kinds have is kept as <see cref="Parameters"/> (key and value). A renewal is a new document: the
/// previous one is kept, marked as superseded, so the history is never lost. The scan, when there is one, lives in the
/// Files service and only its id is kept here. Verifying a document is another responsibility and is not done here.
/// </summary>
public sealed class Document : AuditableEntity
{
    private const int LicenseNumberLength = 11;
    private const string DateFormat = "yyyy-MM-dd";

    private static readonly string[] _licenseCategories = ["A", "B", "C", "D", "E", "AB", "AC", "AD", "AE"];

    private readonly List<DocumentParameter> _parameters = [];

    // Used by Entity Framework.
    private Document()
    {
    }

    /// <summary>The identifier.</summary>
    public Guid Id { get; private set; }

    /// <summary>The account that owns the document.</summary>
    public Guid AccountId { get; private set; }

    /// <summary>The kind of document.</summary>
    public DocumentType Type { get; private set; }

    /// <summary>The number printed on the document.</summary>
    public string Number { get; private set; } = string.Empty;

    /// <summary>The file of the scan in the Files service, when the person sent one.</summary>
    public Guid? FileId { get; private set; }

    /// <summary>When the document was submitted.</summary>
    public DateTimeOffset SubmittedAt { get; private set; }

    /// <summary>When a renewal replaced the document. It is empty while the document is the current one.</summary>
    public DateTimeOffset? SupersededAt { get; private set; }

    /// <summary>What only some kinds of document have, such as the category of a driver licence.</summary>
    public IReadOnlyCollection<DocumentParameter> Parameters => _parameters;

    /// <summary>Whether this is the document of its type that counts for the account.</summary>
    public bool IsCurrent => SupersededAt is null;

    /// <summary>Creates a document of any kind.</summary>
    /// <param name="accountId">The account that owns it.</param>
    /// <param name="type">The kind of document.</param>
    /// <param name="number">The number printed on the document.</param>
    /// <param name="fileId">The scan in the Files service, or <see langword="null"/> when there is none.</param>
    /// <param name="parameters">What only this kind has, by key.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <returns>The new document, which is the current one.</returns>
    public static Document Create(
        Guid accountId,
        DocumentType type,
        string number,
        Guid? fileId,
        IReadOnlyDictionary<string, string> parameters,
        TimeProvider timeProvider)
    {
        if (accountId == Guid.Empty)
            throw new ArgumentException("A document needs an account.", nameof(accountId));

        if (!Enum.IsDefined(type))
            throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown document type.");

        ArgumentException.ThrowIfNullOrWhiteSpace(number);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(timeProvider);

        var document = new Document
        {
            Id = Guid.CreateVersion7(),
            AccountId = accountId,
            Type = type,
            Number = number.Trim(),
            FileId = fileId,
            SubmittedAt = timeProvider.GetUtcNow(),
        };

        document._parameters.AddRange(parameters.Select(parameter => DocumentParameter.Create(document.Id, parameter.Key, parameter.Value)));
        return document;
    }

    /// <summary>
    /// Creates a driver licence. The check is simulated: it only validates the shape and the date, and a licence is valid
    /// through the whole day it expires, counted in the local time zone of the clock.
    /// </summary>
    /// <param name="accountId">The account that owns it.</param>
    /// <param name="number">The licence number, 11 digits.</param>
    /// <param name="category">The licence category.</param>
    /// <param name="expiresOn">The last day the licence is valid.</param>
    /// <param name="fileId">The scan in the Files service, or <see langword="null"/> when there is none.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <returns>The new document, which is the current one.</returns>
    /// <exception cref="BusinessException">The number, the category or the date is not acceptable.</exception>
    public static Document SubmitDriverLicense(
        Guid accountId,
        string number,
        string category,
        DateOnly expiresOn,
        Guid? fileId,
        TimeProvider timeProvider)
    {
        var (normalizedNumber, normalizedCategory) = EnsureDriverLicenseIsAcceptable(number, category, expiresOn, timeProvider);

        var parameters = new Dictionary<string, string>
        {
            [DocumentParameterNames.DriverLicenseCategory] = normalizedCategory,
            [DocumentParameterNames.DriverLicenseExpirationDate] = expiresOn.ToString(DateFormat, CultureInfo.InvariantCulture),
        };

        return Create(accountId, DocumentType.DriverLicense, normalizedNumber, fileId, parameters, timeProvider);
    }

    /// <summary>
    /// Checks the data of a driver licence without creating the document, so a caller can refuse it before it sends a scan
    /// anywhere.
    /// </summary>
    /// <param name="number">The licence number, 11 digits.</param>
    /// <param name="category">The licence category.</param>
    /// <param name="expiresOn">The last day the licence is valid.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <returns>The number and the category as they are kept: trimmed, and the category in upper case.</returns>
    /// <exception cref="BusinessException">The number, the category or the date is not acceptable.</exception>
    public static (string Number, string Category) EnsureDriverLicenseIsAcceptable(
        string number,
        string category,
        DateOnly expiresOn,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(number);
        ArgumentNullException.ThrowIfNull(category);
        ArgumentNullException.ThrowIfNull(timeProvider);

        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var normalizedNumber = number.Trim();
        var normalizedCategory = category.Trim().ToUpperInvariant();

        var numberIsValid = normalizedNumber.Length == LicenseNumberLength && normalizedNumber.All(char.IsAsciiDigit);
        if (!numberIsValid)
            throw new BusinessException($"The driver licence number must have {LicenseNumberLength.ToString(CultureInfo.InvariantCulture)} digits");

        if (!_licenseCategories.Contains(normalizedCategory))
            throw new BusinessException($"The driver licence category must be one of {string.Join(", ", _licenseCategories)}");

        if (expiresOn < today)
            throw new BusinessException("The driver licence is expired");

        return (normalizedNumber, normalizedCategory);
    }

    /// <summary>Reads a parameter.</summary>
    /// <param name="key">One of <see cref="DocumentParameterNames"/>.</param>
    /// <returns>The value, or <see langword="null"/> when the document does not carry it.</returns>
    public string? ParameterValue(string key) =>
        _parameters.FirstOrDefault(parameter => parameter.Key == key)?.Value;
}
