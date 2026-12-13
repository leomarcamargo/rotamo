using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Queries.GetAccountContact;

/// <summary>Handles <see cref="GetAccountContactQuery"/>.</summary>
/// <param name="accountRepository">The account repository.</param>
public sealed class GetAccountContactQueryHandler(IAccountRepository accountRepository)
    : IRequestHandler<GetAccountContactQuery, ContactDto>
{
    /// <inheritdoc />
    public async ValueTask<ContactDto> Handle(
        GetAccountContactQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var account = await accountRepository.GetByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Account), request.AccountId);

        return new ContactDto(account.Id, account.Name, account.Email, account.PhoneNumber);
    }
}
