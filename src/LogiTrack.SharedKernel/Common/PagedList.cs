namespace LogiTrack.SharedKernel.Common;

public sealed class PagedList<T>
{
    private PagedList(IReadOnlyList<T> items, int totalCount, int pageNumber, int pageSize)
    {
        Items = items;
        TotalCount = totalCount;
        PageNumber = pageNumber;
        PageSize = pageSize;
    }

    public IReadOnlyList<T> Items { get; }
    public int TotalCount { get; }
    public int PageNumber { get; }
    public int PageSize { get; }

    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
    public bool IsFirstPage => PageNumber == 1;
    public bool IsLastPage => PageNumber >= TotalPages;

    public static PagedList<T> Create(IReadOnlyList<T> items, int totalCount, PaginationParams paginationParams)
    {
        if (totalCount < 0) throw new ArgumentOutOfRangeException(nameof(totalCount));
        return new PagedList<T>(items, totalCount, paginationParams.PageNumber, paginationParams.PageSize);
    }

    public static PagedList<T> Empty(PaginationParams paginationParams)
        => new([], 0, paginationParams.PageNumber, paginationParams.PageSize);

    public PagedList<TResult> Map<TResult>(Func<T, TResult> mapper)
        => new(Items.Select(mapper).ToList().AsReadOnly(), TotalCount, PageNumber, PageSize);
}
