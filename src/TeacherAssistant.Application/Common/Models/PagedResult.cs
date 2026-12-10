namespace TeacherAssistant.Application.Common.Models;

/// <summary>
/// One page of a list endpoint: the page items plus the totals the client
/// needs to render paging controls. List endpoints return this instead of a
/// bare list (breaking change to the response shape — see PagedResult usage).
/// </summary>
public sealed class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }

    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public static PagedResult<T> Create(IReadOnlyList<T> items, int totalCount, PaginationParams pagination)
        => new()
        {
            Items = items,
            TotalCount = totalCount,
            Page = pagination.NormalizedPage,
            PageSize = pagination.NormalizedPageSize
        };
}
