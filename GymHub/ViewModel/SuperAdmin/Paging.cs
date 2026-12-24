namespace GymHub.ViewModel.SuperAdmin
{
    /// <summary>A page of items together with the metadata needed by list views.</summary>
    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalCount { get; set; }

        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;
        public bool HasPreviousPage => Page > 1;
        public bool HasNextPage => Page < TotalPages;
        public int FirstItemNumber => TotalCount == 0 ? 0 : ((Page - 1) * PageSize) + 1;
        public int LastItemNumber => Math.Min(Page * PageSize, TotalCount);
    }

    /// <summary>Model for the shared SuperAdmin pagination partial.</summary>
    public class PagerVM
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalCount { get; set; }
        public string Area { get; set; } = "SuperAdmin";
        public string Controller { get; set; } = string.Empty;
        public string Action { get; set; } = "Index";
        public Dictionary<string, string> RouteValues { get; set; } = new();

        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;
        public bool HasPreviousPage => Page > 1;
        public bool HasNextPage => Page < TotalPages;
        public int FirstItemNumber => TotalCount == 0 ? 0 : ((Page - 1) * PageSize) + 1;
        public int LastItemNumber => Math.Min(Page * PageSize, TotalCount);
    }
}
