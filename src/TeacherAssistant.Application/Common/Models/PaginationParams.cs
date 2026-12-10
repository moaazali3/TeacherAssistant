namespace TeacherAssistant.Application.Common.Models;

/// <summary>
/// Query-string paging input shared by the paged list endpoints.
/// Page defaults to 1 (minimum 1); PageSize defaults to 50 and is clamped to 1..100.
/// </summary>
public sealed class PaginationParams
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 100;

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = DefaultPageSize;

    public int NormalizedPage => Page < 1 ? 1 : Page;

    public int NormalizedPageSize => Math.Clamp(PageSize, 1, MaxPageSize);

    public int Skip => (NormalizedPage - 1) * NormalizedPageSize;

    public static PaginationParams From(int? page, int? pageSize)
        => new()
        {
            Page = page ?? 1,
            PageSize = pageSize ?? DefaultPageSize
        };
}
