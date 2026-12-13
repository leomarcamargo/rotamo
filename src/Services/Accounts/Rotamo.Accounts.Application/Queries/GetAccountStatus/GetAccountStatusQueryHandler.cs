using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Domain.Abstractions;

namespace Rotamo.Accounts.Application.Queries.GetAccountStatus;

/// <summary>
/// Handles <see cref="GetAccountStatusQuery"/>. An unknown account is a valid answer (<c>Exists</c> is false), not a
/// 404, so a caller can tell an account that is not there from a route that is not there.
/// </summary>
/// <param name="accountRepository">The account repository.</param>
public sealed class GetAccountStatusQueryHandler(IAccountRepository accountRepository)
    : IRequestHandler<GetAccountStatusQuery, AccountStatusDto>
{
    /// <inheritdoc />
    public async ValueTask<AccountStatusDto> Handle(
        GetAccountStatusQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var account = await accountRepository.GetByIdAsync(request.AccountId, cancellationToken);

        return account is null
            ? new AccountStatusDto(request.AccountId, Exists: false, Status: null)
            : new AccountStatusDto(account.Id, Exists: true, account.Status);
    }
}
