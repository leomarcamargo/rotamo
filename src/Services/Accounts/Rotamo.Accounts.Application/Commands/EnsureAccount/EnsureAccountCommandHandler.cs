using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Mappings;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Commands.EnsureAccount;

/// <summary>Handles <see cref="EnsureAccountCommand"/>.</summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="accountFileService">Gets the signed URL of the photo.</param>
public sealed class EnsureAccountCommandHandler(
    IAccountRepository accountRepository,
    IAccountFileService accountFileService)
    : IRequestHandler<EnsureAccountCommand, AccountDto>
{
    /// <inheritdoc />
    public async ValueTask<AccountDto> Handle(
        EnsureAccountCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var account = await accountRepository.FindByIdAsync(request.AccountId, cancellationToken)
            ?? await CreateAsync(request, cancellationToken);

        // The identity provider owns the e-mail, so a change there reaches the account on the next access. The name is
        // the one the person edits and stays as it is.
        var emailChanged = !string.Equals(account.Email, request.Email.Trim(), StringComparison.OrdinalIgnoreCase);
        if (emailChanged)
        {
            account.ChangeEmail(request.Email);
            await accountRepository.SaveChangesAsync(cancellationToken);
        }

        var photoUrl = await accountFileService.GetUrlAsync(account.PhotoFileId, cancellationToken);
        return account.ToDto(photoUrl);
    }

    private async Task<Account> CreateAsync(
        EnsureAccountCommand request,
        CancellationToken cancellationToken)
    {
        var account = Account.Register(request.AccountId, request.Name, request.Email);

        try
        {
            await accountRepository.AddAsync(account, cancellationToken);
            return account;
        }
        catch (BusinessException)
        {
            // Two first requests of the same account can race: the loser reads what the winner saved. Any other
            // refusal, such as an e-mail that belongs to another account, stays an error.
            var existing = await accountRepository.FindByIdAsync(request.AccountId, cancellationToken);
            return existing ?? throw new BusinessException($"An account with the e-mail '{request.Email}' already exists");
        }
    }
}
