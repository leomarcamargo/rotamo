using Mediator;

namespace Rotamo.Accounts.Application.Commands.DeleteAccount;

/// <summary>Deletes an account and its profile photo (LGPD: the photo is personal data).</summary>
/// <param name="AccountId">The account to delete.</param>
public sealed record DeleteAccountCommand(Guid AccountId) : IRequest;
