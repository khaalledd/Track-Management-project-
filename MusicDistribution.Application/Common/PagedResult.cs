namespace MusicDistribution.Application.Common;

/// <summary>
/// One page of results plus the totals a client needs to render paging
/// controls without a second request.
/// </summary>
public class PagedResult<T>
{
    public List<T> Items { get; set; } = [];

    public int Page { get; set; }

    public int PageSize { get; set; }

    /// <summary>Rows matching the filter, not rows on this page.</summary>
    public int TotalCount { get; set; }

    public int TotalPages =>
        PageSize <= 0
            ? 0
            : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage => Page < TotalPages;
}
