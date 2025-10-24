namespace kTracker.Tracker.Server.Requests.Internal
{
    public class SearchCircleRequest
    {
        public DateTimeOffset From { get; set; }
        public DateTimeOffset To { get; set; }
        public int EmployeeId { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double Radius { get; set; }
    }
}
