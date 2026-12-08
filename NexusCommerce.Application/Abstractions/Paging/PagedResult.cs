namespace NexusCommerce.Application.Abstractions.Paging;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize < 1 ? 0 : (int)(((long)TotalCount + PageSize - 1) / PageSize);

    public bool HasNextPage => Page < TotalPages;
}
