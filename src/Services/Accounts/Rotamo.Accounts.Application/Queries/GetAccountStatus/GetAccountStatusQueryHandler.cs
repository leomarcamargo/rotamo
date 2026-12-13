using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Queries.GetAccountStatus;

/// <summary>Handles <see cref="GetAccountStatusQuery"/>.</summary>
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

        var account = await accountRepository.GetByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Account), request.AccountId);

        return new AccountStatusDto(account.Id, account.Status);
    }
}
