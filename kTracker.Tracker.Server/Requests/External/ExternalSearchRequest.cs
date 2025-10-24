using System.Runtime.InteropServices;

namespace kTracker.Tracker.Server.Requests.External
{
    public class ExternalSearchRequest(
        string searchTerm,
        string sortBy = "surname",
        string sortOrder = "asc",
        int page = 1,
        int pageSize = 100)
    {
        public string SearchTerm { get; set; } = searchTerm;
        public string SortBy { get; set; } = sortBy;
        public string SortOrder { get; set; } = sortOrder;
        public int Page { get; set; } = page;
        public int PageSize { get; set; } = pageSize;
        public string TimeZoneId { get; set; } = GetCurrentTimeZoneId();

        public static string GetCurrentTimeZoneId()
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                var windowsTimeZone = TimeZoneInfo.Local;
                return TimeZoneConverter.TZConvert.WindowsToIana(windowsTimeZone.Id);
            }

            return TimeZoneInfo.Local.Id;
        }
    }
}
