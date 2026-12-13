using Mediator;
using Rotamo.Accounts.Application.Dtos;

namespace Rotamo.Accounts.Application.Commands.CompleteDriverLicense;

/// <summary>Completes the driver licence of an account. The check is simulated.</summary>
/// <param name="AccountId">The account.</param>
/// <param name="Number">The licence number, 11 digits.</param>
/// <param name="Category">The licence category.</param>
/// <param name="ExpiresOn">The last day the licence is valid.</param>
public sealed record CompleteDriverLicenseCommand(
    Guid AccountId,
    string Number,
    string Category,
    DateOnly ExpiresOn) : IRequest<AccountDto>;
