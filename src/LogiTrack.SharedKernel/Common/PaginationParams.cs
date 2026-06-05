namespace LogiTrack.SharedKernel.Common;

public sealed record PaginationParams
{
    private const int MaxPageSize = 100;
    private const int DefaultPageSize = 20;
    private const int DefaultPageNumber = 1;

    private int _pageSize = DefaultPageSize;
    private int _pageNumber = DefaultPageNumber;

    public int PageNumber
    {
        get => _pageNumber;
        init => _pageNumber = value < 1 ? DefaultPageNumber : value;
    }

    public int PageSize
    {
        get => _pageSize;
        init => _pageSize = value < 1 ? DefaultPageSize : value > MaxPageSize ? MaxPageSize : value;
    }

    public string? SortBy { get; init; }
    public bool SortDescending { get; init; }
    public string? SearchTerm { get; init; }

    public int Skip => (PageNumber - 1) * PageSize;
    public int Take => PageSize;
}
