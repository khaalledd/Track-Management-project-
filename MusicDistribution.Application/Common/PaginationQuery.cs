namespace MusicDistribution.Application.Common;

/// <summary>
/// Paging parameters as they arrive from the query string.
/// <para>
/// The values are clamped rather than rejected: a client asking for page 0 or
/// a page size of 5000 gets the nearest sensible page instead of a 400, and
/// the cap means no caller can ask the database for the entire table in one
/// request.
/// </para>
/// </summary>
public class PaginationQuery
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    private int _page = DefaultPage;
    private int _pageSize = DefaultPageSize;

    public int Page
    {
        get => _page;
        set => _page = value < 1 ? DefaultPage : value;
    }

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value switch
        {
            < 1 => DefaultPageSize,
            > MaxPageSize => MaxPageSize,
            _ => value
        };
    }

    public int Skip => (Page - 1) * PageSize;
}
