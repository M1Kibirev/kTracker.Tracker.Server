namespace kTracker.Tracker.Server.Requests.Internal
{
    public class SearchLocationRequest
    {
        public DateTimeOffset? FromTime { get; set; } = null;
        public DateTimeOffset? ToTime { get; set; } = null;
        public string TimeZoneId { get; set; } = null!;
        public string SortBy { get; set; } = "updateTime";
        public string SortOrder { get; set; } = "asc";
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
