namespace Rotamo.Backoffice.ApiClients.Models;

/// <summary>One page of a list, as the APIs return it.</summary>
/// <typeparam name="T">The item type.</typeparam>
/// <param name="Items">The items of the page.</param>
/// <param name="Page">The page number, starting at 1.</param>
/// <param name="PageSize">How many items a page holds.</param>
/// <param name="TotalCount">How many items all the pages hold.</param>
public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    /// <summary>Gets how many pages the list has.</summary>
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
