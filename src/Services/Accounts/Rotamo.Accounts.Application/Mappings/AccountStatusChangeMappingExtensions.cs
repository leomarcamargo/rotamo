using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Domain.Entities;

namespace Rotamo.Accounts.Application.Mappings;

/// <summary>Maps the status history to what the use cases return.</summary>
internal static class AccountStatusChangeMappingExtensions
{
    /// <summary>Maps an entry of the status history.</summary>
    /// <param name="statusChange">The entry.</param>
    /// <returns>The DTO.</returns>
    public static AccountStatusChangeDto ToDto(this AccountStatusChange statusChange) =>
        new(
            statusChange.Id,
            statusChange.Action,
            statusChange.Reason,
            statusChange.OperatorId,
            statusChange.OccurredAt);
}
