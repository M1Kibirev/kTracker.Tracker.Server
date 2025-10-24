namespace kTracker.Tracker.Server.Responses
{
    public class SearchResponse<T>(bool success, string message)
    {
        public bool Success { get; set; } = success;
        public string Message { get; set; } = message;
        public int TotalItems { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public List<T> Items { get; set; } = [];
    }
}
