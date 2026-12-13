using Rotamo.Accounts.Domain.Enums;
using Rotamo.Domain.Core.Abstractions;
using Rotamo.Domain.Core.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Domain.Entities;

/// <summary>The profile of a person who uses Rotamo, owned by the Accounts service.</summary>
public sealed class Account : AuditableEntity, IVersioned
{
    // Used by Entity Framework.
    private Account()
    {
    }

    /// <summary>The identifier. It is the <c>sub</c> claim of the token, so the account and its login are the same.</summary>
    public Guid Id { get; private set; }

    /// <summary>The display name.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>The e-mail address.</summary>
    public string Email { get; private set; } = string.Empty;

    /// <summary>The phone number, when given.</summary>
    public string? PhoneNumber { get; private set; }

    /// <summary>Whether the account may start rides.</summary>
    public AccountStatus Status { get; private set; }

    /// <summary>The profile photo in the Files service, while the account has one.</summary>
    public Guid? PhotoFileId { get; private set; }

    /// <inheritdoc />
    public byte[] RowVersion { get; private set; } = [];

    /// <summary>Creates the profile of an account the first time it is seen.</summary>
    /// <param name="id">The account identifier, which is the subject of the token.</param>
    /// <param name="name">The display name, from the token.</param>
    /// <param name="email">The e-mail address, from the token.</param>
    /// <returns>The new account, active and without a photo.</returns>
    public static Account Register(
        Guid id,
        string name,
        string email)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("An account needs an identifier.", nameof(id));

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        return new Account
        {
            Id = id,
            Name = name.Trim(),
            Email = email.Trim(),
            Status = AccountStatus.Active,
        };
    }

    /// <summary>Takes the e-mail address that the identity provider now reports for the account.</summary>
    /// <param name="email">The e-mail address from the token.</param>
    public void ChangeEmail(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        Email = email.Trim();
    }

    /// <summary>
    /// Checks that the account may be deleted. A blocked account may not: deleting it would let the person open a new
    /// account, with no block, with the same login.
    /// </summary>
    /// <exception cref="BusinessException">The account is blocked.</exception>
    public void EnsureCanBeDeleted()
    {
        if (Status == AccountStatus.Blocked)
            throw new BusinessException($"Account '{Id}' is blocked and cannot be deleted");
    }

    /// <summary>Changes the profile data the person edits.</summary>
    /// <param name="name">The display name.</param>
    /// <param name="phoneNumber">The phone number, or <see langword="null"/> to remove it.</param>
    public void UpdateProfile(
        string name,
        string? phoneNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Name = name.Trim();
        PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
    }

    /// <summary>Blocks the account, so it cannot start rides.</summary>
    /// <param name="reason">Why the account is blocked.</param>
    /// <param name="operatorId">The operator who blocks it, which is the subject of the token.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <returns>The entry for the status history, which the caller saves with the account.</returns>
    /// <exception cref="BusinessException">The account is already blocked.</exception>
    public AccountStatusChange Block(
        string reason,
        Guid operatorId,
        TimeProvider timeProvider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentNullException.ThrowIfNull(timeProvider);

        if (Status == AccountStatus.Blocked)
            throw new BusinessException($"Account '{Id}' is already blocked");

        Status = AccountStatus.Blocked;
        return AccountStatusChange.Record(Id, AccountStatusAction.Blocked, reason.Trim(), operatorId, timeProvider.GetUtcNow());
    }

    /// <summary>Lifts the block, so the account may start rides again.</summary>
    /// <param name="operatorId">The operator who lifts it, which is the subject of the token.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <returns>The entry for the status history, which the caller saves with the account.</returns>
    /// <exception cref="BusinessException">The account is not blocked.</exception>
    public AccountStatusChange Unblock(
        Guid operatorId,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        if (Status != AccountStatus.Blocked)
            throw new BusinessException($"Account '{Id}' is not blocked");

        Status = AccountStatus.Active;
        return AccountStatusChange.Record(Id, AccountStatusAction.Unblocked, null, operatorId, timeProvider.GetUtcNow());
    }

    /// <summary>Points the account at a new profile photo.</summary>
    /// <param name="fileId">The file of the new photo in the Files service.</param>
    /// <returns>The file of the photo that was replaced, or <see langword="null"/> when there was none.</returns>
    public Guid? ReplacePhoto(Guid fileId)
    {
        if (fileId == Guid.Empty)
            throw new ArgumentException("A photo needs a file.", nameof(fileId));

        var previous = PhotoFileId;
        PhotoFileId = fileId;
        return previous;
    }

    /// <summary>Removes the profile photo reference.</summary>
    /// <returns>The file of the photo that was removed, or <see langword="null"/> when there was none.</returns>
    public Guid? RemovePhoto()
    {
        var previous = PhotoFileId;
        PhotoFileId = null;
        return previous;
    }
}
