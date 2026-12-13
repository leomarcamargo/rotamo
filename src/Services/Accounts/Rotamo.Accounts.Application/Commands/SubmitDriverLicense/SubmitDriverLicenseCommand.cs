using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Commands.SubmitDriverLicense;

/// <summary>Submits a driver licence, or the renewal of the one the account has.</summary>
/// <param name="AccountId">The account.</param>
/// <param name="Number">The licence number.</param>
/// <param name="Category">The licence category.</param>
/// <param name="ExpiresOn">The last day the licence is valid.</param>
/// <param name="Scan">The scan of the licence, positioned at its start, or <see langword="null"/> when there is none.</param>
/// <param name="ScanLength">The size of the scan in bytes.</param>
/// <param name="ScanFileName">The name the person gave the scan.</param>
public sealed record SubmitDriverLicenseCommand(
    Guid AccountId,
    string Number,
    string Category,
    DateOnly ExpiresOn,
    Stream? Scan,
    long ScanLength,
    string? ScanFileName) : IRequest<DocumentDto>;
